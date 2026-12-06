using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Shell.Interop;

namespace TaskbarIsland.Dock.Services;

public sealed class IconCacheService : IDisposable
{
    private readonly ILogger<IconCacheService> _logger;
    private readonly Dictionary<string, BitmapSource> _cache = [];
    private readonly Dictionary<int, BitmapSource> _systemImageListCache = [];
    private readonly object _lock = new();
    private IntPtr _systemImageList = IntPtr.Zero;
    private bool _disposed;

    public IconCacheService(ILogger<IconCacheService> logger)
    {
        _logger = logger;
        InitializeSystemImageList();
    }

    private void InitializeSystemImageList()
    {
        try
        {
            var shfi = new Win32.SHFILEINFO();
            _systemImageList = Win32.SHGetFileInfo(
                "C:\\Windows\\System32\\shell32.dll",
                0,
                ref shfi,
                (uint)Marshal.SizeOf(shfi),
                Win32.SHGFI_SYSICONINDEX | Win32.SHGFI_SMALLICON);

            if (_systemImageList == IntPtr.Zero)
            {
                _logger.LogWarning("Failed to get system image list");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize system image list");
        }
    }

    public BitmapSource? GetIcon(string filePath, int size = 32)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            return GetDefaultIcon(size);
        }

        var cacheKey = $"{filePath}_{size}";

        lock (_lock)
        {
            if (_cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }
        }

        var icon = ExtractIcon(filePath, size);
        if (icon != null)
        {
            lock (_lock)
            {
                _cache[cacheKey] = icon;
            }
        }

        return icon ?? GetDefaultIcon(size);
    }

    public BitmapSource? GetIconByIndex(int index, int size = 32)
    {
        lock (_lock)
        {
            if (_systemImageListCache.TryGetValue(index, out var cached))
            {
                return cached;
            }
        }

        var icon = ExtractSystemIcon(index, size);
        if (icon != null)
        {
            lock (_lock)
            {
                _systemImageListCache[index] = icon;
            }
        }

        return icon ?? GetDefaultIcon(size);
    }

    public BitmapSource? GetAppIcon(string executablePath, string? appUserModelId, int size = 32)
    {
        if (!string.IsNullOrEmpty(appUserModelId))
        {
            var cacheKey = $"aumid_{appUserModelId}_{size}";
            lock (_lock)
            {
                if (_cache.TryGetValue(cacheKey, out var cached))
                    return cached;
            }
        }

        var icon = GetIcon(executablePath, size);

        if (!string.IsNullOrEmpty(appUserModelId) && icon != null)
        {
            var cacheKey = $"aumid_{appUserModelId}_{size}";
            lock (_lock)
            {
                _cache[cacheKey] = icon;
            }
        }

        return icon ?? GetDefaultIcon(size);
    }

    private BitmapSource? ExtractIcon(string filePath, int size)
    {
        try
        {
            var shfi = new Win32.SHFILEINFO();
            var flags = Win32.SHGFI_ICON | Win32.SHGFI_SMALLICON;

            if (size > 16)
            {
                flags = Win32.SHGFI_ICON | Win32.SHGFI_LARGEICON;
            }

            var result = Win32.SHGetFileInfo(filePath, 0, ref shfi, (uint)Marshal.SizeOf(shfi), flags);

            if (result != IntPtr.Zero && shfi.hIcon != IntPtr.Zero)
            {
                var bitmapSource = Imaging.CreateBitmapSourceFromHIcon(
                    shfi.hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());

                Win32.DestroyIcon(shfi.hIcon);
                bitmapSource.Freeze();
                return bitmapSource;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to extract icon for {FilePath}", filePath);
        }

        return null;
    }

    private BitmapSource? ExtractSystemIcon(int index, int size)
    {
        if (_systemImageList == IntPtr.Zero)
            return null;

        try
        {
            var hIcon = Win32.ImageList_GetIcon(_systemImageList, index, Win32.ILD_TRANSPARENT);
            if (hIcon != IntPtr.Zero)
            {
                var bitmapSource = Imaging.CreateBitmapSourceFromHIcon(
                    hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());

                Win32.DestroyIcon(hIcon);
                bitmapSource.Freeze();
                return bitmapSource;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to extract system icon at index {Index}", index);
        }

        return null;
    }

    private BitmapSource? GetDefaultIcon(int size)
    {
        var key = $"default_{size}";
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var cached))
                return cached;
        }

        try
        {
            var shfi = new Win32.SHFILEINFO();
            var result = Win32.SHGetFileInfo(
                "C:\\Windows\\System32\\shell32.dll",
                0,
                ref shfi,
                (uint)Marshal.SizeOf(shfi),
                Win32.SHGFI_ICON | Win32.SHGFI_SMALLICON);

            if (result != IntPtr.Zero && shfi.hIcon != IntPtr.Zero)
            {
                var bitmapSource = Imaging.CreateBitmapSourceFromHIcon(
                    shfi.hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());

                Win32.DestroyIcon(shfi.hIcon);
                bitmapSource.Freeze();

                lock (_lock)
                {
                    _cache[key] = bitmapSource;
                }

                return bitmapSource;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get default icon");
        }

        return null;
    }

    public void ClearCache()
    {
        lock (_lock)
        {
            _cache.Clear();
            _systemImageListCache.Clear();
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_systemImageList != IntPtr.Zero)
            {
                Win32.ImageList_Destroy(_systemImageList);
                _systemImageList = IntPtr.Zero;
            }
            _disposed = true;
        }
    }
}