using System.Windows;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.Base;

public abstract class WidgetBase : IWidget
{
    protected readonly ILogger _logger;
    protected IWidgetContext? _context;

    protected WidgetBase(ILogger logger)
    {
        _logger = logger;
    }

    public abstract string Id { get; }
    public abstract string DisplayName { get; }
    public virtual WidgetSize DesiredSize => WidgetSize.Auto;

    public virtual async Task InitializeAsync(IWidgetContext context)
    {
        _context = context;
        _logger.LogDebug("Widget {Id} initialized", Id);
        await OnInitializedAsync();
    }

    public abstract UIElement CreateView();

    public virtual Task OnActivateAsync()
    {
        _logger.LogDebug("Widget {Id} activated", Id);
        return Task.CompletedTask;
    }

    public virtual Task OnDeactivateAsync()
    {
        _logger.LogDebug("Widget {Id} deactivated", Id);
        return Task.CompletedTask;
    }

    protected virtual Task OnInitializedAsync() => Task.CompletedTask;

    protected IEventBus EventBus => _context?.EventBus ?? throw new InvalidOperationException("Widget not initialized");
    protected IConfigService Config => _context?.Config ?? throw new InvalidOperationException("Widget not initialized");
    protected IServiceProvider Services => _context?.Services ?? throw new InvalidOperationException("Widget not initialized");

    public virtual void Dispose()
    {
        _logger.LogDebug("Widget {Id} disposed", Id);
    }
}

public sealed class WidgetContext : IWidgetContext
{
    public required IEventBus EventBus { get; init; }
    public required IConfigService Config { get; init; }
    public required IServiceProvider Services { get; init; }
}