using System.ComponentModel.DataAnnotations;

using TaskbarIsland.Core.Models;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record DockConfig
{
    [Range(0, 3)]
    public AppBarEdge Position { get; init; } = AppBarEdge.Bottom;

    [Range(32, 128)]
    public int IconSize { get; init; } = 48;

    [Range(1.0, 3.0)]
    public double ZoomFactor { get; init; } = 1.5;

    [Range(0.1, 1.0)]
    public double ZoomDurationMs { get; init; } = 200;

    public RunningIndicatorStyle RunningIndicator { get; init; } = RunningIndicatorStyle.Dot;

    public string? RunningIndicatorColor { get; init; }

    public bool ShowRunningIndicator { get; init; } = true;

    public bool AutoHide { get; init; } = false;

    [Range(0, 1000)]
    public int AutoHideDelayMs { get; init; } = 500;

    public bool EnableBlur { get; init; } = true;

    public BlurType BlurType { get; init; } = BlurType.Acrylic;

    [Range(0.0, 1.0)]
    public double BackgroundOpacity { get; init; } = 0.6;

    public List<PinnedApp> PinnedApps { get; init; } = [];

    public int MonitorIndex { get; init; } = 0;

    [Range(10, 200)]
    public int Height { get; init; } = 60;

    public CornerRadiusConfig CornerRadius { get; init; } = new();
}

public enum RunningIndicatorStyle
{
    None = 0,
    Dot = 1,
    Bar = 2,
    AccentColor = 3
}

public enum BlurType
{
    None = 0,
    Acrylic = 1,
    Mica = 2,
    MicaAlt = 3,
    BlurBehind = 4
}

public sealed record PinnedApp
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string ExecutablePath { get; init; }
    public string? Arguments { get; init; }
    public string? WorkingDirectory { get; init; }
    public int Order { get; init; }
}

public sealed record CornerRadiusConfig
{
    [Range(0, 50)]
    public double TopLeft { get; init; } = 0;

    [Range(0, 50)]
    public double TopRight { get; init; } = 0;

    [Range(0, 50)]
    public double BottomLeft { get; init; } = 0;

    [Range(0, 50)]
    public double BottomRight { get; init; } = 0;

    public static CornerRadiusConfig None => new(0, 0, 0, 0);
    public static CornerRadiusConfig Rounded(double radius) => new(radius, radius, radius, radius);
    public static CornerRadiusConfig TopRounded(double radius) => new(radius, radius, 0, 0);
    public static CornerRadiusConfig BottomRounded(double radius) => new(0, 0, radius, radius);

    public CornerRadiusConfig() { }

    public CornerRadiusConfig(double topLeft, double topRight, double bottomLeft, double bottomRight)
    {
        TopLeft = topLeft;
        TopRight = topRight;
        BottomLeft = bottomLeft;
        BottomRight = bottomRight;
    }
}