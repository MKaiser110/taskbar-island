using System.Windows.Media.Imaging;

namespace TaskbarIsland.Dock.Models;

public sealed record DockAppItem
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string ExecutablePath { get; init; }
    public string? Arguments { get; init; }
    public string? WorkingDirectory { get; init; }
    public bool IsPinned { get; init; }
    public bool IsRunning { get; init; }
    public int ProcessId { get; init; }
    public int Order { get; init; }
    public BitmapSource? Icon { get; init; }
    public string? AppUserModelId { get; init; }
    public string? WindowTitle { get; init; }
}

public sealed record RunningAppInfo
{
    public required IntPtr Hwnd { get; init; }
    public required int ProcessId { get; init; }
    public required string ProcessName { get; init; }
    public required string WindowTitle { get; init; }
    public required string ExecutablePath { get; init; }
    public string? AppUserModelId { get; init; }
}

public enum DockPosition
{
    Left = 0,
    Top = 1,
    Right = 2,
    Bottom = 3
}