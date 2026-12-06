using System;

namespace TaskbarIsland.Core.Models;

public sealed record MonitorInfo(
    int Index,
    string DeviceName,
    Rect Bounds,
    Rect WorkArea,
    double DpiScaleX,
    double DpiScaleY,
    bool IsPrimary
);

public readonly record struct Rect(double X, double Y, double Width, double Height)
{
    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;

    public static Rect Empty => new(0, 0, 0, 0);

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public override string ToString() => $"Rect[X={X}, Y={Y}, W={Width}, H={Height}]";
}

public enum AppBarEdge
{
    Left = 0,
    Top = 1,
    Right = 2,
    Bottom = 3
}