using System.Windows.Media;

namespace TaskbarIsland.Island.Models;

public sealed record CompactViewData
{
    public string? Title { get; init; }
    public string? Subtitle { get; init; }
    public ImageSource? Icon { get; init; }
    public double? Progress { get; init; } // 0.0 - 1.0
    public bool IsPlaying { get; init; }
    public string? ModuleId { get; init; }
}