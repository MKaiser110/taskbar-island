using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Island.Models;

public sealed record AnimationParameters
{
    public int DurationMs { get; init; } = 300;
    public double Stiffness { get; init; } = 180;
    public double Damping { get; init; } = 20;
    public double Mass { get; init; } = 1;

    public static AnimationParameters FromConfig(AnimationConfig config)
    {
        return new AnimationParameters
        {
            DurationMs = config.DefaultDurationMs,
            Stiffness = config.Spring.Stiffness,
            Damping = config.Spring.Damping,
            Mass = config.Spring.Mass
        };
    }

    public static AnimationParameters Default => new();
}