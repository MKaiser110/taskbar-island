using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Island.Models;
using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Island.Islands;

public interface IIslandModuleRegistry
{
    IReadOnlyList<IslandTab> GetIslandTabs();
    void Refresh();
}

public sealed class IslandModuleRegistry : IIslandModuleRegistry, IDisposable
{
    private readonly ILogger<IslandModuleRegistry> _logger;
    private List<IslandTab> _tabs = new();
    private bool _disposed;

    public IslandModuleRegistry(ILogger<IslandModuleRegistry> logger)
    {
        _logger = logger;
        Refresh();
    }

    public IReadOnlyList<IslandTab> GetIslandTabs() => _tabs;

    public void Refresh()
    {
        try
        {
            // For now, return empty list - widgets will be registered manually
            // TODO: Implement MEF-based discovery when Composition API is ready
            _tabs = new List<IslandTab>();
            _logger.LogDebug("IslandModuleRegistry refreshed: {Count} tabs (manual registration)", _tabs.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh IslandModuleRegistry");
        }
    }

    public void RegisterWidget(IWidget widget, int tabOrder = 0)
    {
        var metadata = GetMetadata(widget);
        if (metadata != null && metadata.IslandTab)
        {
            var tab = new IslandTab
            {
                Id = widget.Id,
                Header = metadata.DisplayName,
                Widget = widget,
                Order = tabOrder
            };
            _tabs.Add(tab);
            _tabs = _tabs.OrderBy(t => t.Order).ToList();
            _logger.LogDebug("Registered island widget: {Id}", widget.Id);
        }
    }

    private IWidgetMetadata? GetMetadata(IWidget widget)
    {
        var type = widget.GetType();

        // Check for IslandTabAttribute (to be created)
        var islandTabAttr = type.GetCustomAttribute<IslandTabAttribute>();
        if (islandTabAttr == null) return null;

        return new WidgetMetadata
        {
            Id = islandTabAttr.Id ?? widget.Id,
            DisplayName = islandTabAttr.DisplayName ?? widget.DisplayName,
            Order = islandTabAttr.Order,
            IslandTab = true,
            TabOrder = islandTabAttr.TabOrder,
            ShowInDock = islandTabAttr.ShowInDock,
            ShowInIsland = islandTabAttr.ShowInIsland
        };
    }

    private sealed class WidgetMetadata : IWidgetMetadata
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int Order { get; set; }
        public bool IslandTab { get; set; }
        public int TabOrder { get; set; }
        public bool ShowInDock { get; set; }
        public bool ShowInIsland { get; set; }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
    }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class IslandTabAttribute : Attribute
{
    public string? Id { get; init; }
    public string? DisplayName { get; init; }
    public int Order { get; init; }
    public int TabOrder { get; init; }
    public bool ShowInDock { get; init; }
    public bool ShowInIsland { get; init; } = true;
}