using System.ComponentModel.DataAnnotations;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record IslandConfig
{
    public bool Enabled { get; init; } = true;

    [Range(20, 100)]
    public int CompactHeight { get; init; } = 36;

    [Range(200, 800)]
    public int ExpandedWidth { get; init; } = 400;

    [Range(80, 300)]
    public int ExpandedHeight { get; init; } = 120;

    public bool ExpandOnHover { get; init; } = false;

    [Range(50, 2000)]
    public int HoverDelayMs { get; init; } = 200;

    public bool ExpandOnClick { get; init; } = true;

    public bool ClickThroughInCompact { get; init; } = true;

    public bool CloseOnClickOutside { get; init; } = true;

    public bool CloseOnFocusLoss { get; init; } = false;

    public bool EnableFlickUpHide { get; init; } = false;

    [Range(100, 5000)]
    public double FlickUpVelocityThreshold { get; init; } = 1500;

    public GameModeConfig GameMode { get; init; } = new();

    public FullscreenConfig Fullscreen { get; init; } = new();

    public AnimationConfig Animation { get; init; } = new();

    public BlurType BlurType { get; init; } = BlurType.Acrylic;

    [Range(0.0, 1.0)]
    public double BackgroundOpacity { get; init; } = 0.7;
}

public sealed record GameModeConfig
{
    public bool Enabled { get; init; } = true;

    public bool ShowSystemStatsInstead { get; init; } = true;

    public SystemStatsConfig SystemStats { get; init; } = new();
}

public sealed record SystemStatsConfig
{
    public bool ShowCpu { get; init; } = true;
    public bool ShowGpu { get; init; } = true;
    public bool ShowRam { get; init; } = true;
    public bool ShowTemperature { get; init; } = false;
    public int UpdateIntervalMs { get; init; } = 1000;
}

public sealed record FullscreenConfig
{
    public bool AutoHide { get; init; } = true;

    [Range(100, 5000)]
    public int DetectionIntervalMs { get; init; } = 500;

    public bool DetectBorderless { get; init; } = true;

    public List<string> ExcludedProcesses { get; init; } = [];
}