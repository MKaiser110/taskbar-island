using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Core.Models;
using TaskbarIsland.Shell.Interop;

namespace TaskbarIsland.Shell.Services;

[SupportedOSPlatform("windows")]
internal sealed class AppBarService : IAppBarService, IDisposable
{
    private readonly ILogger<AppBarService> _logger;
    private readonly IDisplayService _displayService;
    private IntPtr _appBarHandle = IntPtr.Zero;
    private readonly int _callbackMessageId;
    private AppBarEdge _currentEdge = AppBarEdge.Bottom;
    private int _currentMonitorIndex = 0;
    private bool _isRegistered;
    private readonly object _lock = new();

    public event Action<Rect>? WorkAreaChanged;

    public AppBarService(ILogger<AppBarService> logger, IDisplayService displayService)
    {
        _logger = logger;
        _displayService = displayService;
        _callbackMessageId = RegisterCallbackMessage();
    }

    public async Task RegisterAsync(AppBarEdge edge, int monitorIndex = 0)
    {
        lock (_lock)
        {
            if (_isRegistered)
            {
                _logger.LogWarning("AppBar already registered, unregistering first");
                UnregisterInternal();
            }

            _currentEdge = edge;
            _currentMonitorIndex = monitorIndex;

            var monitor = _displayService.GetMonitors().ElementAtOrDefault(monitorIndex)
                ?? _displayService.GetPrimaryMonitor();

            _appBarHandle = CreateMessageWindow();
            if (_appBarHandle == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to create AppBar message window");
            }

            var abd = new Win32.APPBARDATA
            {
                cbSize = Marshal.SizeOf<Win32.APPBARDATA>(),
                hWnd = _appBarHandle,
                uCallbackMessage = _callbackMessageId,
                uEdge = (int)edge
            };

            var result = Win32.SHAppBarMessage(Win32.ABM_NEW, ref abd);
            if (result == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                _logger.LogError("ABM_NEW failed with error {Error}", error);
                throw new InvalidOperationException($"Failed to register AppBar: {error}");
            }

            _logger.LogInformation("AppBar registered: Edge={Edge}, Monitor={MonitorIndex}", edge, monitorIndex);

            SetPositionInternal(monitor.WorkArea);
            _isRegistered = true;
        }

        await Task.CompletedTask;
    }

    public async Task SetPositionAsync(Rect bounds)
    {
        lock (_lock)
        {
            if (!_isRegistered || _appBarHandle == IntPtr.Zero)
            {
                _logger.LogWarning("AppBar not registered, cannot set position");
                return;
            }

            SetPositionInternal(bounds);
        }

        await Task.CompletedTask;
    }

    public async Task UnregisterAsync()
    {
        lock (_lock)
        {
            UnregisterInternal();
        }

        await Task.CompletedTask;
    }

    private void UnregisterInternal()
    {
        if (!_isRegistered || _appBarHandle == IntPtr.Zero)
        {
            return;
        }

        var abd = new Win32.APPBARDATA
        {
            cbSize = Marshal.SizeOf<Win32.APPBARDATA>(),
            hWnd = _appBarHandle
        };

        Win32.SHAppBarMessage(Win32.ABM_REMOVE, ref abd);
        _logger.LogInformation("AppBar unregistered");

        if (_appBarHandle != IntPtr.Zero)
        {
            Win32.DestroyWindow(_appBarHandle);
            _appBarHandle = IntPtr.Zero;
        }

        _isRegistered = false;
    }

    private void SetPositionInternal(Rect workArea)
    {
        if (!_isRegistered || _appBarHandle == IntPtr.Zero)
        {
            return;
        }

        var monitor = _displayService.GetMonitors().ElementAtOrDefault(_currentMonitorIndex)
            ?? _displayService.GetPrimaryMonitor();

        var screenBounds = monitor.Bounds;
        var edge = _currentEdge;

        Rect requestedRect;
        int height = 48; // Default dock height
        int width = 48;  // Default dock width for vertical

        switch (edge)
        {
            case AppBarEdge.Bottom:
                requestedRect = new Rect(
                    screenBounds.X,
                    screenBounds.Bottom - height,
                    screenBounds.Width,
                    height);
                break;
            case AppBarEdge.Top:
                requestedRect = new Rect(
                    screenBounds.X,
                    screenBounds.Y,
                    screenBounds.Width,
                    height);
                break;
            case AppBarEdge.Left:
                requestedRect = new Rect(
                    screenBounds.X,
                    screenBounds.Y,
                    width,
                    screenBounds.Height);
                break;
            case AppBarEdge.Right:
                requestedRect = new Rect(
                    screenBounds.Right - width,
                    screenBounds.Y,
                    width,
                    screenBounds.Height);
                break;
            default:
                requestedRect = new Rect(
                    screenBounds.X,
                    screenBounds.Bottom - height,
                    screenBounds.Width,
                    height);
                break;
        }

        var abd = new Win32.APPBARDATA
        {
            cbSize = Marshal.SizeOf<Win32.APPBARDATA>(),
            hWnd = _appBarHandle,
            uEdge = (int)edge,
            rc = Win32.RECT.FromRect(requestedRect)
        };

        Win32.SHAppBarMessage(Win32.ABM_QUERYPOS, ref abd);
        Win32.SHAppBarMessage(Win32.ABM_SETPOS, ref abd);

        var newWorkArea = abd.rc.ToRect();
        _logger.LogDebug("AppBar position set: {Rect}", requestedRect);
        _logger.LogDebug("New work area: {Rect}", newWorkArea);

        WorkAreaChanged?.Invoke(newWorkArea);
    }

    private IntPtr CreateMessageWindow()
    {
        var wndProc = new Win32.WndProcDelegate(WndProc);
        var hInstance = Win32.GetModuleHandle(null);

        var wc = new Win32.WNDCLASSEX
        {
            cbSize = Marshal.SizeOf<Win32.WNDCLASSEX>(),
            style = 0,
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(wndProc),
            cbClsExtra = 0,
            cbWndExtra = 0,
            hInstance = hInstance,
            hIcon = IntPtr.Zero,
            hCursor = IntPtr.Zero,
            hbrBackground = IntPtr.Zero,
            lpszMenuName = null,
            lpszClassName = "TaskbarIslandAppBarWindow",
            hIconSm = IntPtr.Zero
        };

        if (!Win32.RegisterClassEx(ref wc))
        {
            int error = Marshal.GetLastWin32Error();
            _logger.LogError("Failed to register AppBar window class: {Error}", error);
            return IntPtr.Zero;
        }

        var handle = Win32.CreateWindowEx(
            0,
            wc.lpszClassName,
            "TaskbarIslandAppBarWindow",
            0,
            0, 0, 0, 0,
            IntPtr.Zero,
            IntPtr.Zero,
            hInstance,
            IntPtr.Zero);

        if (handle == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            _logger.LogError("Failed to create AppBar window: {Error}", error);
            return IntPtr.Zero;
        }

        GC.KeepAlive(wndProc);
        return handle;
    }

    private int RegisterCallbackMessage()
    {
        return (int)Win32.RegisterWindowMessage("TaskbarIslandAppBarCallback");
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == (uint)_callbackMessageId)
        {
            switch ((int)wParam)
            {
                case Win32.ABN_POSCHANGED:
                    _logger.LogDebug("ABN_POSCHANGED received");
                    var monitor = _displayService.GetMonitors().ElementAtOrDefault(_currentMonitorIndex)
                        ?? _displayService.GetPrimaryMonitor();
                    SetPositionInternal(monitor.WorkArea);
                    break;
                case Win32.ABN_STATECHANGE:
                    _logger.LogDebug("ABN_STATECHANGE received");
                    break;
                case Win32.ABN_FULLSCREENAPP:
                    _logger.LogDebug("ABN_FULLSCREENAPP received");
                    break;
                case Win32.ABN_WINDOWARRANGE:
                    _logger.LogDebug("ABN_WINDOWARRANGE received");
                    break;
            }
        }

        return Win32.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        UnregisterAsync().Wait(TimeSpan.FromSeconds(2));
    }
}