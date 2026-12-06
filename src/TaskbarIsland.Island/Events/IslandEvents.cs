using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Island.Models;

namespace TaskbarIsland.Island.Events;

public sealed record IslandStateChangedEvent : IEvent
{
    public required IslandState OldState { get; init; }
    public required IslandState NewState { get; init; }
    public IslandExpandTrigger? ExpandTrigger { get; init; }
    public IslandCollapseTrigger? CollapseTrigger { get; init; }
}

public sealed record IslandTabChangedEvent : IEvent
{
    public required string OldTabId { get; init; }
    public required string NewTabId { get; init; }
}

public sealed record FullscreenStateChangedEvent : IEvent
{
    public required bool IsFullscreen { get; init; }
    public required string ProcessName { get; init; }
    public required bool IsExclusive { get; init; }
    public required IntPtr WindowHandle { get; init; }
}

public sealed record IslandCompactDataUpdatedEvent : IEvent
{
    public required CompactViewData? Data { get; init; }
}