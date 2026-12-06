using System.Windows;
using System.Windows.Input;

using TaskbarIsland.Widgets.Interfaces;

namespace TaskbarIsland.Island.Models;

public sealed class IslandTab
{
    public required string Id { get; init; }
    public required string Header { get; init; }
    public required IWidget Widget { get; init; }
    public required int Order { get; init; }
    public UIElement? Content { get; set; }
    public bool IsLoaded { get; set; }
}