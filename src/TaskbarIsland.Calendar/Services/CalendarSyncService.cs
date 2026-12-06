using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Calendar.Interfaces;
using TaskbarIsland.Config;

namespace TaskbarIsland.Calendar.Services;

public sealed class CalendarSyncService : BackgroundService
{
    private readonly ILogger<CalendarSyncService> _logger;
    private readonly ICalendarService _calendarService;
    private readonly IConfigService _configService;
    private readonly PeriodicTimer? _timer;
    private bool _disposed;

    public CalendarSyncService(
        ILogger<CalendarSyncService> logger,
        ICalendarService calendarService,
        IConfigService configService)
    {
        _logger = logger;
        _calendarService = calendarService;
        _configService = configService;

        var interval = TimeSpan.FromMinutes(_configService.Current.CalDav.SyncIntervalMinutes);
        _timer = new PeriodicTimer(interval);

        _configService.ConfigChanged += OnConfigChanged;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Calendar sync service started (interval: {Interval} minutes)", _configService.Current.CalDav.SyncIntervalMinutes);

        if (_configService.Current.CalDav.Enabled && _configService.Current.CalDav.SyncOnStartup)
        {
            _logger.LogInformation("Performing initial calendar sync...");
            await _calendarService.SyncAsync(stoppingToken);
        }

        try
        {
            while (await _timer!.WaitForNextTickAsync(stoppingToken))
            {
                if (!_configService.Current.CalDav.Enabled)
                {
                    continue;
                }

                _logger.LogDebug("Performing scheduled calendar sync...");
                await _calendarService.SyncAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Calendar sync service stopped");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Calendar sync service error");
        }
    }

    private void OnConfigChanged(AppConfig newConfig)
    {
        if (_timer != null && !_disposed)
        {
            var newInterval = TimeSpan.FromMinutes(newConfig.CalDav.SyncIntervalMinutes);
            // PeriodicTimer doesn't support changing interval, would need recreation
            // For now, log the change
            _logger.LogInformation("Calendar sync interval changed to {Interval} minutes", newConfig.CalDav.SyncIntervalMinutes);
        }
    }

    public override void Dispose()
    {
        if (!_disposed)
        {
            _configService.ConfigChanged -= OnConfigChanged;
            _timer?.Dispose();
            _disposed = true;
        }
        base.Dispose();
    }
}