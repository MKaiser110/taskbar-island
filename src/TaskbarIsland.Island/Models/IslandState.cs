namespace TaskbarIsland.Island.Models;

public enum IslandState
{
    Hidden,
    Compact,
    Expanded
}

public enum IslandExpandTrigger
{
    Click,
    Hover,
    Hotkey,
    FlickUpShow
}

public enum IslandCollapseTrigger
{
    ClickOutside,
    EscapeKey,
    Hotkey,
    FocusLoss,
    FlickUpHide,
    FullscreenEntered
}