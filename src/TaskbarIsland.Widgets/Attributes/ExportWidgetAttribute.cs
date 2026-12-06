using System;
using System.ComponentModel.Composition;

using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Widgets.Attributes;

[MetadataAttribute]
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ExportWidgetAttribute : ExportAttribute, IWidgetMetadata
{
    public ExportWidgetAttribute(string id, string displayName)
        : base(typeof(IWidget))
    {
        Id = id;
        DisplayName = displayName;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public int Order { get; set; } = 0;
    public bool IslandTab { get; set; } = false;
    public int TabOrder { get; set; } = 0;
    public bool ShowInDock { get; set; } = true;
    public bool ShowInIsland { get; set; } = true;
}