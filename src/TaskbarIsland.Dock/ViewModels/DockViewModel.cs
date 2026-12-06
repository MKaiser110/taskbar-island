using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Dock.Models;
using TaskbarIsland.Dock.Services;
using TaskbarIsland.Widgets.WidgetHost;

namespace TaskbarIsland.Dock.ViewModels;

public sealed class DockViewModel : INotifyPropertyChanged
{
    private readonly ILogger<DockViewModel> _logger;
    private readonly IConfigService _configService;
    private readonly WidgetHostService _widgetHost;
    private ObservableCollection<DockAppItem> _pinnedApps = [];
    private ObservableCollection<DockAppItem> _runningApps = [];
    private DockConfig _config;

    public IServiceProvider Services { get; }

    public DockViewModel(
        ILogger<DockViewModel> logger,
        IConfigService configService,
        WidgetHostService widgetHost,
        IServiceProvider services)
    {
        _logger = logger;
        _configService = configService;
        _widgetHost = widgetHost;
        Services = services;
        _config = configService.Current.Dock;

        _configService.ConfigChanged += OnConfigChanged;
        InitializePinnedApps();
    }

    public ObservableCollection<DockAppItem> PinnedApps
    {
        get => _pinnedApps;
        private set
        {
            _pinnedApps = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<DockAppItem> RunningApps
    {
        get => _runningApps;
        private set
        {
            _runningApps = value;
            OnPropertyChanged();
        }
    }

    public DockWidgetHostControl WidgetHost => new();

    public CornerRadiusConfig CornerRadius => _config.CornerRadius;

    private void OnConfigChanged(AppConfig newConfig)
    {
        _config = newConfig.Dock;
        OnPropertyChanged(nameof(CornerRadius));
        InitializePinnedApps();
    }

    private void InitializePinnedApps()
    {
        var apps = new ObservableCollection<DockAppItem>();

        foreach (var pinned in _config.PinnedApps.OrderBy(p => p.Order))
        {
            apps.Add(new DockAppItem
            {
                Id = pinned.Id,
                DisplayName = pinned.DisplayName,
                ExecutablePath = pinned.ExecutablePath,
                Arguments = pinned.Arguments,
                WorkingDirectory = pinned.WorkingDirectory,
                IsPinned = true,
                IsRunning = false,
                Order = pinned.Order
            });
        }

        PinnedApps = apps;
    }

    public void UpdateConfig(DockConfig config)
    {
        _config = config;
        OnPropertyChanged(nameof(CornerRadius));
        InitializePinnedApps();
    }

    public void UpdateRunningApps(IReadOnlyList<RunningAppInfo> runningApps, IconCacheService iconCache)
    {
        var currentRunning = RunningApps.Where(r => !r.IsPinned).ToList();
        var newRunning = new List<DockAppItem>();

        foreach (var app in runningApps)
        {
            var existing = currentRunning.FirstOrDefault(r => r.ProcessId == app.ProcessId);
            var icon = iconCache.GetAppIcon(app.ExecutablePath, app.AppUserModelId, _config.IconSize);

            if (existing != null)
            {
                newRunning.Add(existing with
                {
                    IsRunning = true,
                    Icon = icon,
                    WindowTitle = app.WindowTitle
                });
            }
            else
            {
                var isPinned = PinnedApps.Any(p => p.ExecutablePath == app.ExecutablePath);

                newRunning.Add(new DockAppItem
                {
                    Id = $"running_{app.ProcessId}",
                    DisplayName = app.ProcessName,
                    ExecutablePath = app.ExecutablePath,
                    IsPinned = isPinned,
                    IsRunning = true,
                    ProcessId = app.ProcessId,
                    Icon = icon,
                    AppUserModelId = app.AppUserModelId,
                    WindowTitle = app.WindowTitle
                });
            }
        }

        foreach (var pinned in PinnedApps)
        {
            var running = runningApps.FirstOrDefault(r => r.ExecutablePath == pinned.ExecutablePath);
            if (running != null)
            {
                var icon = iconCache.GetAppIcon(pinned.ExecutablePath, running.AppUserModelId, _config.IconSize);
                newRunning.Add(pinned with
                {
                    IsRunning = true,
                    Icon = icon,
                    ProcessId = running.ProcessId,
                    AppUserModelId = running.AppUserModelId,
                    WindowTitle = running.WindowTitle
                });
            }
            else
            {
                newRunning.Add(pinned with { IsRunning = false });
            }
        }

        RunningApps = new ObservableCollection<DockAppItem>(
            newRunning.OrderBy(r => r.IsPinned ? 0 : 1).ThenBy(r => r.Order));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}