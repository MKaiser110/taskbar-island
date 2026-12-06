using System.ComponentModel.DataAnnotations;

using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Config;

public sealed record AppConfig
{
    [Required]
    public GeneralConfig General { get; init; } = new();

    [Required]
    public DockConfig Dock { get; init; } = new();

    [Required]
    public IslandConfig Island { get; init; } = new();

    [Required]
    public WidgetsConfig Widgets { get; init; } = new();

    [Required]
    public HotkeysConfig Hotkeys { get; init; } = new();

    [Required]
    public AppearanceConfig Appearance { get; init; } = new();

    [Required]
    public CalDavConfig CalDav { get; init; } = new();
}

public sealed record GeneralConfig
{
    public bool StartWithWindows { get; init; } = true;
    public bool StartMinimized { get; init; } = false;
    public bool CheckForUpdates { get; init; } = true;
    public string Language { get; init; } = "de-DE";
    public LogLevel LogLevel { get; init; } = LogLevel.Information;
}

public enum LogLevel
{
    Verbose = 0,
    Debug = 1,
    Information = 2,
    Warning = 3,
    Error = 4,
    Fatal = 5
}