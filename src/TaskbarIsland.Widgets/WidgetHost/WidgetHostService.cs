using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Reflection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Widgets.Base;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.WidgetHost;

public sealed class WidgetHostService : IDisposable
{
    private readonly ILogger<WidgetHostService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfigService _configService;
    private readonly IEventBus _eventBus;
    private CompositionContainer? _container;
    private AggregateCatalog? _catalog;
    private readonly List<IWidget> _widgets = [];
    private bool _disposed;

    public IReadOnlyList<IWidget> Widgets => _widgets.AsReadOnly();

    public WidgetHostService(
        ILogger<WidgetHostService> logger,
        IServiceProvider serviceProvider,
        IConfigService configService,
        IEventBus eventBus)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _configService = configService;
        _eventBus = eventBus;
    }

    public async Task InitializeAsync()
    {
        _catalog = new AggregateCatalog();
        _catalog.Catalogs.Add(new AssemblyCatalog(Assembly.GetExecutingAssembly()));

        _container = new CompositionContainer(_catalog, CompositionOptions.DisableSilentRejection);

        var batch = new CompositionBatch();
        batch.AddExportedValue(_serviceProvider);
        batch.AddExportedValue(_configService);
        batch.AddExportedValue(_eventBus);
        batch.AddExportedValue(this);
        _container.Compose(batch);

        _container.SatisfyImportsOnce(this);

        var widgetImports = _container.GetExports<IWidget, IWidgetMetadata>();

        foreach (var export in widgetImports)
        {
            var widget = export.Value;
            var metadata = export.Metadata;

            var shouldLoad = true;

            if (metadata.ShowInDock || metadata.ShowInIsland)
            {
                var widgetsConfig = _configService.Current.Widgets;
                var widgetConfig = GetWidgetConfig(widgetsConfig, metadata.Id);
                shouldLoad = IsEnabled(widgetConfig);
            }

            if (shouldLoad)
            {
                try
                {
                    var context = new WidgetContext
                    {
                        EventBus = _eventBus,
                        Config = _configService,
                        Services = _serviceProvider
                    };

                    await widget.InitializeAsync(context);
                    _widgets.Add(widget);
                    _logger.LogInformation("Widget loaded: {Id} ({DisplayName})", widget.Id, widget.DisplayName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to initialize widget {Id}", metadata.Id);
                }
            }
            else
            {
                _logger.LogDebug("Widget disabled in config: {Id}", metadata.Id);
            }
        }

        _widgets.Sort((a, b) => GetWidgetOrder(b).CompareTo(GetWidgetOrder(a)));
    }

    private int GetWidgetOrder(IWidget widget)
    {
        var widgetsConfig = _configService.Current.Widgets;
        var widgetConfig = GetWidgetConfig(widgetsConfig, widget.Id);
        return GetOrder(widgetConfig);
    }

    private object? GetWidgetConfig(WidgetsConfig widgetsConfig, string widgetId)
    {
        return widgetId switch
        {
            "clock" => widgetsConfig.Clock,
            "calendar" => widgetsConfig.Calendar,
            "media" => widgetsConfig.Media,
            "bluetooth" => widgetsConfig.Bluetooth,
            "timer" => widgetsConfig.Timer,
            "screenshot" => widgetsConfig.Screenshot,
            _ => null
        };
    }

    private bool IsEnabled(object? config) => config?.GetType().GetProperty("Enabled")?.GetValue(config) as bool? ?? true;
    private int GetOrder(object? config) => config?.GetType().GetProperty("Order")?.GetValue(config) as int? ?? 0;
    private bool GetShowInDock(object? config) => config?.GetType().GetProperty("ShowInDock")?.GetValue(config) as bool? ?? true;
    private bool GetShowInIsland(object? config) => config?.GetType().GetProperty("ShowInIsland")?.GetValue(config) as bool? ?? true;

    public IReadOnlyList<IWidget> GetDockWidgets()
    {
        return _widgets.Where(w => GetShowInDock(GetWidgetConfig(_configService.Current.Widgets, w.Id))).ToList();
    }

    public IReadOnlyList<IWidget> GetIslandWidgets()
    {
        return _widgets.Where(w => GetShowInIsland(GetWidgetConfig(_configService.Current.Widgets, w.Id))).ToList();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            foreach (var widget in _widgets)
            {
                try
                {
                    widget.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error disposing widget {Id}", widget.Id);
                }
            }
            _widgets.Clear();
            _container?.Dispose();
            _catalog?.Dispose();
            _disposed = true;
        }
    }
}