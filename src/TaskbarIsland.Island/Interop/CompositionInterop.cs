using System;
using System.Numerics;
using System.Windows;

namespace TaskbarIsland.Island.Interop;

/// <summary>
/// Placeholder for Composition API interop - currently using WPF animations.
/// TODO: Implement proper WinUI Composition API integration when Microsoft.Toolkit.Wpf.UI.Composition
/// or WindowsXamlHost is available and stable.
/// </summary>
internal static class CompositionInterop
{
    public static Vector3 ToVector3(this System.Windows.Point point, float z = 0f)
        => new((float)point.X, (float)point.Y, z);

    public static Vector3 ToVector3(this System.Windows.Size size, float z = 1f)
        => new((float)size.Width, (float)size.Height, z);

    public static Vector3 ToVector3(this System.Windows.Rect rect, float z = 0f)
        => new((float)rect.X, (float)rect.Y, z);

    public static Vector2 ToVector2(this System.Windows.Point point)
        => new((float)point.X, (float)point.Y);

    public static Vector2 ToVector2(this System.Windows.Size size)
        => new((float)size.Width, (float)size.Height);
}