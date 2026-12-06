using System.Windows;

using TaskbarIsland.Config;
using TaskbarIsland.Core.Interfaces;

namespace TaskbarIsland.Widgets.Interfaces;

public interface IWidget : IDisposable
{
    string Id { get; }
    string DisplayName { get; }
    WidgetSize DesiredSize { get; }
    Task InitializeAsync(IWidgetContext context);
    UIElement CreateView();
    Task OnActivateAsync();
    Task OnDeactivateAsync();
}

public interface ICompactWidget
{
    UIElement CreateCompactView();
}

public interface IWidgetContext
{
    IEventBus EventBus { get; }
    IConfigService Config { get; }
    IServiceProvider Services { get; }
}

public interface IWidgetMetadata
{
    string Id { get; }
    string DisplayName { get; }
    int Order { get; }
    bool IslandTab { get; }
    int TabOrder { get; }
    bool ShowInDock { get; }
    bool ShowInIsland { get; }
}

public enum WidgetSize
{
    Small,
    Medium,
    Large,
    Auto
}