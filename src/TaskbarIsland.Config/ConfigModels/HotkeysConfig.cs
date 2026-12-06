using System.ComponentModel.DataAnnotations;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record HotkeysConfig
{
    public HotkeyConfig ToggleIsland { get; init; } = new("Win+Shift+Space");
    public HotkeyConfig ToggleDock { get; init; } = new("Win+Alt+D");
    public HotkeyConfig OpenConfig { get; init; } = new("Win+Alt+S");
    public HotkeyConfig CommandBar { get; init; } = new("Win+Space");
    public HotkeyConfig ScreenshotArea { get; init; } = new("Win+Shift+S");
    public HotkeyConfig ScreenshotWindow { get; init; } = new("Win+Shift+W");
    public HotkeyConfig ScreenshotFullscreen { get; init; } = new("Win+Shift+F");
}

public sealed record HotkeyConfig
{
    public string Keys { get; init; } = string.Empty;
    public bool Enabled { get; init; } = true;

    public HotkeyConfig() { }

    public HotkeyConfig(string keys)
    {
        Keys = keys;
    }

    public static implicit operator HotkeyConfig(string keys) => new(keys);
}