using System.Net;
using System.Text;
using System.Xml.Linq;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Calendar.Cache;
using TaskbarIsland.Calendar.Interfaces;
using TaskbarIsland.Calendar.Models;
using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Calendar.Services;

public sealed class CalDavService : ICalendarService, IDisposable
{
    private readonly ILogger<CalDavService> _logger;
    private readonly IConfigService _configService;
    private readonly ICredentialManagerService _credentialManager;
    private readonly ICalendarCache _cache;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private bool _disposed;

    public event Action<CalendarSyncResult>? SyncCompleted;

    public CalDavService(
        ILogger<CalDavService> logger,
        IConfigService configService,
        ICredentialManagerService credentialManager,
        ICalendarCache cache,
        HttpClient httpClient)
    {
        _logger = logger;
        _configService = configService;
        _credentialManager = credentialManager;
        _cache = cache;
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(DateRange range, CancellationToken cancellationToken = default)
    {
        var config = _configService.Current.CalDav;
        if (!config.Enabled || config.Accounts.Count == 0)
        {
            return [];
        }

        var allEvents = new List<CalendarEvent>();

        foreach (var account in config.Accounts.Where(a => a.IsEnabled))
        {
            try
            {
                var events = await LoadEventsFromCacheOrServer(account, range, cancellationToken);
                allEvents.AddRange(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load events for account {AccountId}", account.Id);
            }
        }

        return allEvents.OrderBy(e => e.Start).ToList();
    }

    private async Task<IReadOnlyList<CalendarEvent>> LoadEventsFromCacheOrServer(
        CalDavAccountConfig account,
        DateRange range,
        CancellationToken cancellationToken)
    {
        var cachedEvents = await _cache.LoadEventsAsync(account.Id);
        var now = DateTime.UtcNow;
        var cacheAge = now - cachedEvents
            .Select(e => e.Start)
            .DefaultIfEmpty(DateTime.MinValue)
            .Max();

        if (cachedEvents.Count > 0 && cacheAge < TimeSpan.FromHours(1))
        {
            _logger.LogDebug("Using cached events for account {AccountId} ({Count} events)", account.Id, cachedEvents.Count);
            return FilterEventsByRange(cachedEvents, range);
        }

        return await FetchEventsFromServer(account, range, cancellationToken);
    }

    private async Task<IReadOnlyList<CalendarEvent>> FetchEventsFromServer(
        CalDavAccountConfig account,
        DateRange range,
        CancellationToken cancellationToken)
    {
        var password = _credentialManager.GetPassword(account.Id);
        if (string.IsNullOrEmpty(password))
        {
            _logger.LogWarning("No password found for account {AccountId}", account.Id);
            throw new InvalidOperationException($"No password stored for account {account.Id}");
        }

        var request = CreateCalDavRequest(account, range);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{account.Username}:{password}")));

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _logger.LogWarning("Authentication failed for account {AccountId}", account.Id);
            throw new UnauthorizedAccessException($"Authentication failed for account {account.Id}");
        }

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var events = ParseCalDavResponse(content, account);

        await _cache.SaveEventsAsync(account.Id, events);
        return events;
    }

    private static HttpRequestMessage CreateCalDavRequest(CalDavAccountConfig account, DateRange range)
    {
        var request = new HttpRequestMessage(new HttpMethod("REPORT"), account.Url.TrimEnd('/') + "/")
        {
            Content = new StringContent(CreateCalDavQuery(range), Encoding.UTF8, "application/xml")
        };
        request.Headers.Add("Depth", "1");
        request.Headers.Add("Prefer", "return=minimal");
        return request;
    }

    private static string CreateCalDavQuery(DateRange range)
    {
        var start = range.Start.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
        var end = range.End.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");

        return $@"<?xml version=""1.0"" encoding=""utf-8"" ?>
<C:calendar-query xmlns:C=""urn:ietf:params:xml:ns:caldav"" xmlns:D=""DAV:"">
    <D:prop>
        <D:getetag />
        <C:calendar-data />
    </D:prop>
    <C:filter>
        <C:comp-filter name=""VCALENDAR"">
            <C:comp-filter name=""VEVENT"">
                <C:time-range start=""{start}"" end=""{end}"" />
            </C:comp-filter>
        </C:comp-filter>
    </C:filter>
</C:calendar-query>";
    }

    private static List<CalendarEvent> ParseCalDavResponse(string xmlContent, CalDavAccountConfig account)
    {
        var events = new List<CalendarEvent>();

        try
        {
            var doc = XDocument.Parse(xmlContent);
            var nsDav = XNamespace.Get("DAV:");
            var nsCalDav = XNamespace.Get("urn:ietf:params:xml:ns:caldav");

            var responses = doc.Descendants(nsDav + "response");
            foreach (var response in responses)
            {
                var href = response.Element(nsDav + "href")?.Value;
                var propStat = response.Element(nsDav + "propstat");
                var status = propStat?.Element(nsDav + "status")?.Value;

                if (status?.Contains("200") != true)
                {
                    continue;
                }

                var calendarData = propStat?.Element(nsDav + "prop")?.Element(nsCalDav + "calendar-data")?.Value;
                if (string.IsNullOrEmpty(calendarData))
                {
                    continue;
                }

                var parsedEvents = ParseICalendar(calendarData, account, href);
                events.AddRange(parsedEvents);
            }
        }
        catch (Exception ex)
        {
            // Log but don't throw - return what we could parse
            System.Diagnostics.Debug.WriteLine($"CalDAV parse error: {ex.Message}");
        }

        return events;
    }

    private static List<CalendarEvent> ParseICalendar(string icalContent, CalDavAccountConfig account, string? href)
    {
        var events = new List<CalendarEvent>();

        try
        {
            var lines = icalContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            CalendarEvent? currentEvent = null;
            var inVEvent = false;
            var descriptionBuilder = new StringBuilder();

            foreach (var rawLine in lines)
            {
                var line = rawLine.TrimEnd('\r');

                if (line == "BEGIN:VEVENT")
                {
                    inVEvent = true;
                    currentEvent = new CalendarEvent
                    {
                        Id = Guid.NewGuid().ToString(),
                        AccountId = account.Id,
                        Title = string.Empty,
                        Start = DateTime.MinValue,
                        End = DateTime.MinValue
                    };
                }
                else if (line == "END:VEVENT" && currentEvent != null)
                {
                    if (currentEvent.Title.Length > 0 && currentEvent.Start != DateTime.MinValue)
                    {
                        currentEvent = currentEvent with { Description = descriptionBuilder.ToString() };
                        events.Add(currentEvent);
                    }
                    currentEvent = null;
                    inVEvent = false;
                    descriptionBuilder.Clear();
                }
                else if (inVEvent && currentEvent != null)
                {
                    ParseICalendarLine(line, ref currentEvent, descriptionBuilder, account, href);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iCal parse error: {ex.Message}");
        }

        return events;
    }

    private static void ParseICalendarLine(
        string line,
        ref CalendarEvent? currentEvent,
        StringBuilder descriptionBuilder,
        CalDavAccountConfig account,
        string? href)
    {
        if (currentEvent == null) return;

        var colonIndex = line.IndexOf(':');
        if (colonIndex <= 0) return;

        var name = line[..colonIndex].ToUpperInvariant();
        var value = line[(colonIndex + 1)..];

        switch (name)
        {
            case "UID":
                currentEvent = currentEvent with { Id = value };
                break;
            case "SUMMARY":
                currentEvent = currentEvent with { Title = value };
                break;
            case "DESCRIPTION":
                if (descriptionBuilder.Length > 0) descriptionBuilder.Append('\n');
                descriptionBuilder.Append(value);
                break;
            case "DTSTART":
            case "DTSTART;VALUE=DATE":
                currentEvent = currentEvent with { Start = ParseICalDateTime(value), IsAllDay = name.Contains("VALUE=DATE") };
                break;
            case "DTEND":
            case "DTEND;VALUE=DATE":
                currentEvent = currentEvent with { End = ParseICalDateTime(value) };
                break;
            case "LOCATION":
                currentEvent = currentEvent with { Location = value };
                break;
            case "RRULE":
                currentEvent = currentEvent with { IsRecurring = true, RecurrenceRule = value };
                break;
            case "CATEGORIES":
                break;
        }
    }

    private static DateTime ParseICalDateTime(string value)
    {
        value = value.Trim();

        if (value.Length == 8 && value.All(char.IsDigit))
        {
            return DateTime.ParseExact(value, "yyyyMMdd", null, System.Globalization.DateTimeStyles.AssumeUniversal);
        }

        if (value.Length >= 15 && value.EndsWith('Z'))
        {
            return DateTime.ParseExact(value, "yyyyMMdd'T'HHmmss'Z'", null, System.Globalization.DateTimeStyles.AdjustToUniversal);
        }

        var formats = new[]
        {
            "yyyyMMdd'T'HHmmss",
            "yyyyMMdd'T'HHmmss'Z'",
            "yyyyMMdd",
            "yyyy-MM-dd'T'HH:mm:ss",
            "yyyy-MM-dd'T'HH:mm:ss'Z'"
        };

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(value, format, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var result))
            {
                return result;
            }
        }

        return DateTime.TryParse(value, out var parsed) ? parsed : DateTime.MinValue;
    }

    private static List<CalendarEvent> FilterEventsByRange(IReadOnlyList<CalendarEvent> events, DateRange range)
    {
        return events
            .Where(e => e.End >= range.Start && e.Start <= range.End)
            .ToList();
    }

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        await _syncLock.WaitAsync(cancellationToken);
        try
        {
            var config = _configService.Current.CalDav;
            if (!config.Enabled)
            {
                return;
            }

            var range = DateRange.FromDays(
                config.Accounts.Max(a => a.PastDaysToLoad),
                config.Accounts.Max(a => a.FutureDaysToLoad));

            var allEvents = new List<CalendarEvent>();

            foreach (var account in config.Accounts.Where(a => a.IsEnabled))
            {
                CalendarSyncResult result;

                try
                {
                    var events = await FetchEventsFromServer(account, range, cancellationToken);
                    allEvents.AddRange(events);
                    result = new CalendarSyncResult
                    {
                        AccountId = account.Id,
                        Success = true,
                        EventsLoaded = events.Count
                    };
                }
                catch (Exception ex)
                {
                    result = new CalendarSyncResult
                    {
                        AccountId = account.Id,
                        Success = false,
                        ErrorMessage = ex.Message
                    };
                    _logger.LogError(ex, "Sync failed for account {AccountId}", account.Id);
                }

                SyncCompleted?.Invoke(result);
            }

            _logger.LogInformation("Calendar sync completed: {TotalEvents} total events", allEvents.Count);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    public async Task<IReadOnlyList<CalendarAccount>> GetAccountsAsync()
    {
        var config = _configService.Current.CalDav;
        var accounts = new List<CalendarAccount>();

        foreach (var acc in config.Accounts)
        {
            var hasPassword = !string.IsNullOrEmpty(_credentialManager.GetPassword(acc.Id));
            accounts.Add(new CalendarAccount
            {
                Id = acc.Id,
                DisplayName = acc.DisplayName,
                Url = acc.Url,
                Username = acc.Username,
                Color = acc.Color,
                IsEnabled = acc.IsEnabled && hasPassword,
                ReadOnly = acc.ReadOnly,
                PastDaysToLoad = acc.PastDaysToLoad,
                FutureDaysToLoad = acc.FutureDaysToLoad
            });
        }

        return accounts;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _syncLock.Dispose();
            _httpClient.Dispose();
            _disposed = true;
        }
    }
}