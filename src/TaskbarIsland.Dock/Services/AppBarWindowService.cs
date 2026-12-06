using System.Windows;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Core.Models;

using CoreRect = TaskbarIsland.Core.Models.Rect;
using MonitorInfo = TaskbarIsland.Core.Models.MonitorInfo;
using WpfRect = System.Windows.Rect;

namespace TaskbarIsland.Dock.Services;

public sealed class AppBarWindowService : IDisposable
{
    private readonly ILogger<AppBarWindowService> _logger;
    private readonly IAppBarService _appBarService;
    private readonly IConfigService _configService;
    private readonly IDisplayService _displayService;
    private Window? _window;
    private bool _disposed;
    private bool _isRegistered;

    public AppBarWindowService(
        ILogger<AppBarWindowService> logger,
        IAppBarService appBarService,
        IConfigService configService,
        IDisplayService displayService)
    {
        _logger = logger;
        _appBarService = appBarService;
        _configService = configService;
        _displayService = displayService;

        _configService.ConfigChanged += OnConfigChanged;
        _appBarService.WorkAreaChanged += OnWorkAreaChanged;
    }

    public void AttachWindow(Window window)
    {
        _window = window;
        _window.Loaded += OnWindowLoaded;
        _window.Closed += OnWindowClosed;
    }

    private async void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (_window == null) return;

        try
        {
            var config = _configService.Current.Dock;
            var monitor = _displayService.GetMonitors().ElementAtOrDefault(config.MonitorIndex)
                ?? _displayService.GetPrimaryMonitor();

            var edge = config.Position;
            await _appBarService.RegisterAsync(edge, config.MonitorIndex);
            _isRegistered = true;

            UpdateWindowPosition(ToWpfRect(monitor.WorkArea));
            _logger.LogInformation("Dock AppBar registered on monitor {MonitorIndex} at {Edge}", config.MonitorIndex, edge);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register Dock AppBar");
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        UnregisterAsync().Wait(TimeSpan.FromSeconds(3));
    }

    private void OnConfigChanged(AppConfig newConfig)
    {
        if (_window == null || !_isRegistered) return;

        var config = newConfig.Dock;
        var monitor = _displayService.GetMonitors().ElementAtOrDefault(config.MonitorIndex)
            ?? _displayService.GetPrimaryMonitor();

        _ = UpdatePositionAsync(config, monitor);
    }

    private void OnWorkAreaChanged(CoreRect workArea)
    {
        if (_window == null || !_isRegistered) return;

        _window.Dispatcher.InvokeAsync(() =>
        {
            UpdateWindowPosition(ToWpfRect(workArea));
        });
    }

    private async Task UpdatePositionAsync(DockConfig config, MonitorInfo monitor)
    {
        try
        {
            if (config.Position != _configService.Current.Dock.Position)
            {
                await _appBarService.UnregisterAsync();
                await _appBarService.RegisterAsync(config.Position, config.MonitorIndex);
            }

            UpdateWindowPosition(ToWpfRect(monitor.WorkArea));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update dock position");
        }
    }

    private void UpdateWindowPosition(System.Windows.Rect workArea)
    {
        if (_window == null) return;

        var config = _configService.Current.Dock;
        var monitor = _displayService.GetMonitors().ElementAtOrDefault(config.MonitorIndex)
            ?? _displayService.GetPrimaryMonitor();

        var bounds = CalculateBounds(workArea, config);

        _window.Left = bounds.X;
        _window.Top = bounds.Y;
        _window.Width = bounds.Width;
        _window.Height = bounds.Height;

        _appBarService.SetPositionAsync(ToCoreRect(bounds)).ConfigureAwait(false);
    }

    private System.Windows.Rect CalculateBounds(System.Windows.Rect workArea, DockConfig config)
    {
        var height = config.Height;
        var edge = config.Position;

        return edge switch
        {
            AppBarEdge.Bottom => new System.Windows.Rect(workArea.X, workArea.Bottom - height, workArea.Width, height),
            AppBarEdge.Top => new System.Windows.Rect(workArea.X, workArea.Y, workArea.Width, height),
            AppBarEdge.Left => new System.Windows.Rect(workArea.X, workArea.Y, height, workArea.Height),
            AppBarEdge.Right => new System.Windows.Rect(workArea.Right - height, workArea.Y, height, workArea.Height),
            _ => new System.Windows.Rect(workArea.X, workArea.Bottom - height, workArea.Width, height)
        };
    }

    public async Task UnregisterAsync()
    {
        if (!_isRegistered) return;

        try
        {
            await _appBarService.UnregisterAsync();
            _isRegistered = false;
            _logger.LogInformation("Dock AppBar unregistered");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unregister Dock AppBar");
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _configService.ConfigChanged -= OnConfigChanged;
            _appBarService.WorkAreaChanged -= OnWorkAreaChanged;

            if (_window != null)
            {
                _window.Loaded -= OnWindowLoaded;
                _window.Closed -= OnWindowClosed;
            }

            UnregisterAsync().Wait(TimeSpan.FromSeconds(2));
            _disposed = true;
        }
    }

    private static WpfRect ToWpfRect(CoreRect coreRect)
    {
        return new WpfRect(coreRect.X, coreRect.Y, coreRect.Width, coreRect.Height);
    }

    private static CoreRect ToCoreRect(WpfRect wpfRect)
    {
        return new CoreRect(wpfRect.X, wpfRect.Y, wpfRect.Width, wpfRect.Height);
    }
}