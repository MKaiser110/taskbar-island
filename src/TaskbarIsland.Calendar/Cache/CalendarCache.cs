using System.Text.Json;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Calendar.Models;

namespace TaskbarIsland.Calendar.Cache;

public interface ICalendarCache
{
    Task SaveEventsAsync(string accountId, IReadOnlyList<CalendarEvent> events);
    Task<IReadOnlyList<CalendarEvent>> LoadEventsAsync(string accountId);
    Task ClearAsync(string accountId);
    Task ClearAllAsync();
}

public sealed class CalendarCache : ICalendarCache
{
    private readonly ILogger<CalendarCache> _logger;
    private readonly string _cacheDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public CalendarCache(ILogger<CalendarCache> logger)
    {
        _logger = logger;
        _cacheDirectory = GetCacheDirectory();
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        Directory.CreateDirectory(_cacheDirectory);
    }

    private static string GetCacheDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "TaskbarIsland", "calendar-cache");
    }

    private string GetCacheFilePath(string accountId)
    {
        var safeId = string.Join("_", accountId.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_cacheDirectory, $"{safeId}.json");
    }

    public async Task SaveEventsAsync(string accountId, IReadOnlyList<CalendarEvent> events)
    {
        try
        {
            var filePath = GetCacheFilePath(accountId);
            var wrapper = new CacheWrapper
            {
                AccountId = accountId,
                SavedAt = DateTime.UtcNow,
                Events = events.ToList()
            };

            var json = JsonSerializer.Serialize(wrapper, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
            _logger.LogDebug("Cached {Count} events for account {AccountId}", events.Count, accountId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save calendar cache for account {AccountId}", accountId);
        }
    }

    public async Task<IReadOnlyList<CalendarEvent>> LoadEventsAsync(string accountId)
    {
        try
        {
            var filePath = GetCacheFilePath(accountId);
            if (!File.Exists(filePath))
            {
                return [];
            }

            var json = await File.ReadAllTextAsync(filePath);
            var wrapper = JsonSerializer.Deserialize<CacheWrapper>(json, _jsonOptions);
            return wrapper?.Events ?? [];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load calendar cache for account {AccountId}", accountId);
            return [];
        }
    }

    public async Task ClearAsync(string accountId)
    {
        try
        {
            var filePath = GetCacheFilePath(accountId);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogDebug("Cleared calendar cache for account {AccountId}", accountId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear calendar cache for account {AccountId}", accountId);
        }

        await Task.CompletedTask;
    }

    public async Task ClearAllAsync()
    {
        try
        {
            if (Directory.Exists(_cacheDirectory))
            {
                foreach (var file in Directory.GetFiles(_cacheDirectory, "*.json"))
                {
                    File.Delete(file);
                }
                _logger.LogInformation("Cleared all calendar caches");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear all calendar caches");
        }

        await Task.CompletedTask;
    }

    private sealed class CacheWrapper
    {
        public required string AccountId { get; init; }
        public DateTime SavedAt { get; init; }
        public required List<CalendarEvent> Events { get; init; }
    }
}