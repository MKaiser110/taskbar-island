using System.Diagnostics;
using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Dock.Models;
using TaskbarIsland.Shell.Interop;

namespace TaskbarIsland.Dock.Services;

public sealed class RunningAppsService : IDisposable
{
    private readonly ILogger<RunningAppsService> _logger;
    private readonly IconCacheService _iconCache;
    private readonly System.Timers.Timer _refreshTimer;
    private readonly List<RunningAppInfo> _runningApps = [];
    private readonly object _lock = new();
    private bool _disposed;

    public event Action<IReadOnlyList<RunningAppInfo>>? RunningAppsChanged;

    public RunningAppsService(ILogger<RunningAppsService> logger, IconCacheService iconCache)
    {
        _logger = logger;
        _iconCache = iconCache;

        _refreshTimer = new System.Timers.Timer(2000)
        {
            AutoReset = true
        };
        _refreshTimer.Elapsed += async (s, e) => await RefreshAsync().ConfigureAwait(false);
    }

    public void Start()
    {
        _refreshTimer.Start();
        _ = RefreshAsync().ConfigureAwait(false);
    }

    public void Stop()
    {
        _refreshTimer.Stop();
    }

    public IReadOnlyList<RunningAppInfo> GetRunningApps()
    {
        lock (_lock)
        {
            return _runningApps.ToList();
        }
    }

    public async Task RefreshAsync()
    {
        try
        {
            var apps = await Task.Run(EnumerateRunningApps);
            lock (_lock)
            {
                _runningApps.Clear();
                _runningApps.AddRange(apps);
            }
            RunningAppsChanged?.Invoke(_runningApps);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh running apps");
        }
    }

    private List<RunningAppInfo> EnumerateRunningApps()
    {
        var apps = new List<RunningAppInfo>();
        var seenProcessIds = new HashSet<int>();

        Win32.EnumWindows((hwnd, lParam) =>
        {
            try
            {
                if (!Win32.IsWindowVisible(hwnd))
                    return true;

                var className = GetWindowClassName(hwnd);
                if (IsSystemWindow(className))
                    return true;

                Win32.GetWindowThreadProcessId(hwnd, out var processId);
                if (processId == 0 || processId == (uint)Process.GetCurrentProcess().Id)
                    return true;

                if (seenProcessIds.Contains((int)processId))
                    return true;

                var process = Process.GetProcessById((int)processId);
                var executablePath = process.MainModule?.FileName ?? string.Empty;

                if (string.IsNullOrEmpty(executablePath) || IsBackgroundProcess(process))
                    return true;

                var windowTitle = GetWindowText(hwnd);
                var appUserModelId = GetAppUserModelId(hwnd);

                apps.Add(new RunningAppInfo
                {
                    Hwnd = hwnd,
                    ProcessId = (int)processId,
                    ProcessName = process.ProcessName,
                    WindowTitle = windowTitle,
                    ExecutablePath = executablePath,
                    AppUserModelId = appUserModelId
                });

                seenProcessIds.Add((int)processId);
            }
            catch
            {
            }

            return true;
        }, IntPtr.Zero);

        return apps;
    }

    private static bool IsSystemWindow(string className)
    {
        var systemClasses = new[]
        {
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "DV2ControlHost",
            "Windows.UI.Core.CoreWindow",
            "ApplicationFrameWindow",
            "Progman",
            "WorkerW"
        };

        return systemClasses.Any(c => className.Contains(c, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsBackgroundProcess(Process process)
    {
        var backgroundProcesses = new[]
        {
            "svchost", "csrss", "wininit", "services", "lsass", "winlogon",
            "fontdrvhost", "dwm", "taskhostw", "sihost", "startmenuexperiencehost",
            "textinputhost", "searchhost", "searchapp", "searchui"
        };

        return backgroundProcesses.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
    }

    private static string GetWindowClassName(IntPtr hwnd)
    {
        var sb = new System.Text.StringBuilder(256);
        Win32.GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetWindowText(IntPtr hwnd)
    {
        var length = Win32.GetWindowTextLength(hwnd);
        if (length == 0) return string.Empty;

        var sb = new System.Text.StringBuilder(length + 1);
        Win32.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string? GetAppUserModelId(IntPtr hwnd)
    {
        try
        {
            var riid = typeof(Win32.IPropertyStore).GUID;
            var hr = Win32.SHGetPropertyStoreForWindow(hwnd, ref riid, out var propertyStore);
            if (hr == 0 && propertyStore != null)
            {
                var propVariant = new Win32.PROPVARIANT();
                var propertyKey = Win32.PKEY_AppUserModel_ID;
                var result = propertyStore.GetValue(ref propertyKey.fmtid, ref propVariant);
                if (result == 0 && propVariant.vt == 31) // VT_LPWSTR
                {
                    return Marshal.PtrToStringUni(propVariant.pwszVal);
                }
            }
        }
        catch
        {
        }
        return null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            _disposed = true;
        }
    }
}