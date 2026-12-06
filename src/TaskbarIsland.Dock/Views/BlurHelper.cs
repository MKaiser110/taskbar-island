using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Dock.Views;

public static class BlurHelper
{
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    private struct MARGINS
    {
        public int cxLeftWidth;
        public int cxRightWidth;
        public int cyTopHeight;
        public int cyBottomHeight;
    }

    private enum DWMWINDOWATTRIBUTE
    {
        DWMWA_SYSTEMBACKDROP_TYPE = 38
    }

    private enum DWM_SYSTEMBACKDROP_TYPE
    {
        DWMSBT_AUTO = 0,
        DWMSBT_NONE = 1,
        DWMSBT_MAINWINDOW = 2,      // Mica
        DWMSBT_TRANSIENTWINDOW = 3, // Acrylic
        DWMSBT_TABBEDWINDOW = 4
    }

    private enum WindowCompositionAttribute
    {
        WCA_ACCENT_POLICY = 19
    }

    private enum AccentState
    {
        ACCENT_DISABLED = 0,
        ACCENT_ENABLE_GRADIENT = 1,
        ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
        ACCENT_ENABLE_BLURBEHIND = 3,
        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
        ACCENT_INVALID_STATE = 5
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public WindowCompositionAttribute Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    public static void ApplyBlur(Window window, BlurType blurType, double opacity, ILogger? logger = null)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
            {
                logger?.LogWarning("Window handle not available for blur");
                return;
            }

            window.Background = System.Windows.Media.Brushes.Transparent;

            var success = false;

            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22523)) // Windows 11 22H2+
            {
                success = TrySetSystemBackdrop(hwnd, blurType, logger);
            }

            if (!success)
            {
                success = TrySetAcrylicBlurLegacy(hwnd, blurType, opacity, logger);
            }

            if (!success)
            {
                logger?.LogWarning("All blur methods failed, window will be transparent");
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Failed to apply blur to window");
        }
    }

    private static bool TrySetSystemBackdrop(IntPtr hwnd, BlurType blurType, ILogger? logger)
    {
        try
        {
            int backdropType = blurType switch
            {
                BlurType.Mica => (int)DWM_SYSTEMBACKDROP_TYPE.DWMSBT_MAINWINDOW,
                BlurType.Acrylic => (int)DWM_SYSTEMBACKDROP_TYPE.DWMSBT_TRANSIENTWINDOW,
                BlurType.MicaAlt => (int)DWM_SYSTEMBACKDROP_TYPE.DWMSBT_TABBEDWINDOW,
                _ => (int)DWM_SYSTEMBACKDROP_TYPE.DWMSBT_AUTO
            };

            var result = DwmSetWindowAttribute(hwnd, (int)DWMWINDOWATTRIBUTE.DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));

            if (result == 0)
            {
                logger?.LogDebug("Applied system backdrop: {BlurType}", blurType);

                var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref margins);

                return true;
            }

            logger?.LogDebug("DwmSetWindowAttribute failed with HRESULT: 0x{Result:X}", result);
            return false;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "System backdrop not available");
            return false;
        }
    }

    private static bool TrySetAcrylicBlurLegacy(IntPtr hwnd, BlurType blurType, double opacity, ILogger? logger)
    {
        try
        {
            var accent = new AccentPolicy
            {
                AccentState = blurType == BlurType.BlurBehind ? AccentState.ACCENT_ENABLE_BLURBEHIND : AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                AccentFlags = 0,
                GradientColor = (int)(opacity * 255) << 24,
                AnimationId = 0
            };

            var accentStructSize = Marshal.SizeOf(accent);
            var accentPtr = Marshal.AllocHGlobal(accentStructSize);
            Marshal.StructureToPtr(accent, accentPtr, false);

            var data = new WindowCompositionAttributeData
            {
                Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                Data = accentPtr,
                SizeOfData = accentStructSize
            };

            var result = SetWindowCompositionAttribute(hwnd, ref data);
            Marshal.FreeHGlobal(accentPtr);

            if (result == 1)
            {
                logger?.LogDebug("Applied legacy acrylic blur: {BlurType}", blurType);
                return true;
            }

            logger?.LogDebug("SetWindowCompositionAttribute failed with result: {Result}", result);
            return false;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Legacy acrylic blur not available");
            return false;
        }
    }

    public static void RemoveBlur(Window window, ILogger? logger = null)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            int backdropType = (int)DWM_SYSTEMBACKDROP_TYPE.DWMSBT_NONE;
            DwmSetWindowAttribute(hwnd, (int)DWMWINDOWATTRIBUTE.DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));

            var accent = new AccentPolicy { AccentState = AccentState.ACCENT_DISABLED };
            var accentStructSize = Marshal.SizeOf(accent);
            var accentPtr = Marshal.AllocHGlobal(accentStructSize);
            Marshal.StructureToPtr(accent, accentPtr, false);

            var data = new WindowCompositionAttributeData
            {
                Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                Data = accentPtr,
                SizeOfData = accentStructSize
            };

            SetWindowCompositionAttribute(hwnd, ref data);
            Marshal.FreeHGlobal(accentPtr);

            logger?.LogDebug("Blur removed from window");
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Failed to remove blur");
        }
    }
}