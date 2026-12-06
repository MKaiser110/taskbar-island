using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Events;
using TaskbarIsland.Island.Models;

namespace TaskbarIsland.Island.Services;

public interface IGameModeService
{
    event Action<CompactViewData>? GameModeDataUpdated;
    bool IsGameModeActive { get; }
}

public sealed class GameModeService : IGameModeService, IHostedService, IDisposable
{
    private readonly ILogger<GameModeService> _logger;
    private readonly GameModeConfig _config;
    private readonly IFullscreenDetector _fullscreenDetector;
    private readonly Timer _updateTimer;
    private PerformanceCounter? _cpuCounter;
    private PerformanceCounter? _ramCounter;
    private bool _isGameModeActive;
    private bool _disposed;

    public event Action<CompactViewData>? GameModeDataUpdated;

    public bool IsGameModeActive => _isGameModeActive;

    public GameModeService(
        ILogger<GameModeService> logger,
        IOptions<IslandConfig> config,
        IFullscreenDetector fullscreenDetector)
    {
        _logger = logger;
        _config = config.Value.GameMode;
        _fullscreenDetector = fullscreenDetector;

        _fullscreenDetector.FullscreenStateChanged += OnFullscreenStateChanged;

        _updateTimer = new Timer(UpdateStats, null, Timeout.Infinite, Timeout.Infinite);

        InitializeCounters();
    }

    private void InitializeCounters()
    {
        try
        {
            if (_config.SystemStats.ShowCpu)
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                _cpuCounter.NextValue();
            }

            if (_config.SystemStats.ShowRam)
            {
                _ramCounter = new PerformanceCounter("Memory", "Available MBytes", true);
                _ramCounter.NextValue();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to initialize performance counters (may need admin for GPU)");
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("GameModeService starting");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("GameModeService stopping");
        _updateTimer.Change(Timeout.Infinite, Timeout.Infinite);
        return Task.CompletedTask;
    }

    private void OnFullscreenStateChanged(FullscreenStateChangedEvent evt)
    {
        if (!_config.Enabled || !_config.ShowSystemStatsInstead) return;

        var wasActive = _isGameModeActive;
        _isGameModeActive = evt.IsFullscreen && evt.IsExclusive;

        if (_isGameModeActive != wasActive)
        {
            _logger.LogInformation("Game Mode {State}: {Process}", _isGameModeActive ? "activated" : "deactivated", evt.ProcessName);

            if (_isGameModeActive)
            {
                _updateTimer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(_config.SystemStats.UpdateIntervalMs));
            }
            else
            {
                _updateTimer.Change(Timeout.Infinite, Timeout.Infinite);
            }

            GameModeDataUpdated?.Invoke(new CompactViewData
            {
                Title = _isGameModeActive ? "Game Mode" : null,
                Subtitle = _isGameModeActive ? evt.ProcessName : null,
                ModuleId = "gamemode"
            });
        }
    }

    private void UpdateStats(object? state)
    {
        if (!_isGameModeActive || _disposed) return;

        try
        {
            var parts = new List<string>();

            if (_config.SystemStats.ShowCpu && _cpuCounter != null)
            {
                var cpu = _cpuCounter.NextValue();
                parts.Add($"CPU: {cpu:F0}%");
            }

            if (_config.SystemStats.ShowRam && _ramCounter != null)
            {
                var availableMb = _ramCounter.NextValue();
                var totalMb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024 / 1024;
                var usedPercent = 100 - (availableMb / totalMb * 100);
                parts.Add($"RAM: {usedPercent:F0}%");
            }

            var data = new CompactViewData
            {
                Title = "Game Mode",
                Subtitle = string.Join(" | ", parts),
                ModuleId = "gamemode"
            };

            GameModeDataUpdated?.Invoke(data);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update game mode stats");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _fullscreenDetector.FullscreenStateChanged -= OnFullscreenStateChanged;
        _updateTimer.Dispose();
        _cpuCounter?.Dispose();
        _ramCounter?.Dispose();
    }
}