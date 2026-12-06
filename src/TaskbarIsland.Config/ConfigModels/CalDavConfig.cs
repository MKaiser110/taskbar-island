using System.ComponentModel.DataAnnotations;

namespace TaskbarIsland.Config.ConfigModels;

public sealed record CalDavConfig
{
    public bool Enabled { get; init; } = false;
    public List<CalDavAccountConfig> Accounts { get; init; } = [];

    [Range(1, 1440)]
    public int SyncIntervalMinutes { get; init; } = 15;

    public bool SyncOnStartup { get; init; } = true;
    public bool ShowSyncErrors { get; init; } = true;
}

public sealed record CalDavAccountConfig
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Url { get; init; }
    public required string Username { get; init; }
    public string? PasswordReference { get; init; }
    public string? Color { get; init; } = "#0078D4";
    public bool IsEnabled { get; init; } = true;
    public bool ReadOnly { get; init; } = false;

    [Range(1, 365)]
    public int PastDaysToLoad { get; init; } = 30;

    [Range(1, 365)]
    public int FutureDaysToLoad { get; init; } = 90;
}