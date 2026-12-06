using System.ComponentModel.DataAnnotations;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record AppearanceConfig
{
    public Theme Theme { get; init; } = Theme.Glass;

    [Range(0.0, 1.0)]
    public double GlobalOpacity { get; init; } = 0.8;

    public bool FollowSystemTheme { get; init; } = true;

    public AccentColorConfig AccentColor { get; init; } = new();

    public FontConfig Font { get; init; } = new();

    public AnimationConfig Animation { get; init; } = new();
}

public enum Theme
{
    None = 0,
    White = 1,
    Black = 2,
    Tahoe = 3,
    Glass = 4,
    IOS = 5,
    Midnight = 6,
    Clean = 7,
    Custom = 8
}

public sealed record AccentColorConfig
{
    public bool UseSystemAccent { get; init; } = true;
    public string? CustomColor { get; init; }
    public bool ApplyToRunningIndicator { get; init; } = true;
    public bool ApplyToSelection { get; init; } = true;
    public bool ApplyToFocusBorder { get; init; } = true;
}

public sealed record FontConfig
{
    public string Family { get; init; } = "Segoe UI Variable";
    public double Size { get; init; } = 13;
    public FontWeight Weight { get; init; } = FontWeight.Normal;
}

public enum FontWeight
{
    Thin = 100,
    ExtraLight = 200,
    Light = 300,
    Normal = 400,
    Medium = 500,
    SemiBold = 600,
    Bold = 700,
    ExtraBold = 800,
    Black = 900
}

public sealed record AnimationConfig
{
    public bool Enabled { get; init; } = true;
    public bool ReducedMotion { get; init; } = false;

    [Range(50, 2000)]
    public int DefaultDurationMs { get; init; } = 200;

    public SpringConfig Spring { get; init; } = new();
}

public sealed record SpringConfig
{
    [Range(10, 500)]
    public double Stiffness { get; init; } = 180;

    [Range(1, 50)]
    public double Damping { get; init; } = 20;

    [Range(0.1, 10)]
    public double Mass { get; init; } = 1;
}