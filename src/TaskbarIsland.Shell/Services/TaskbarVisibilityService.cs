using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Shell.Interop;

namespace TaskbarIsland.Shell.Services;

[SupportedOSPlatform("windows")]
internal sealed class TaskbarVisibilityService : ITaskbarVisibilityService, IDisposable
{
    private readonly ILogger<TaskbarVisibilityService> _logger;
    private readonly List<IntPtr> _taskbarHandles = [];
    private readonly List<int> _originalStates = [];
    private bool _isHidden;
    private readonly object _lock = new();

    public event Action<bool>? VisibilityChanged;

    public bool IsHidden => _isHidden;

    public TaskbarVisibilityService(ILogger<TaskbarVisibilityService> logger)
    {
        _logger = logger;
        CacheTaskbarHandles();
        ReadOriginalStates();
    }

    public async Task HideAsync()
    {
        lock (_lock)
        {
            if (_isHidden)
            {
                _logger.LogDebug("Taskbar already hidden");
                return;
            }

            RefreshHandlesIfNeeded();

            foreach (var handle in _taskbarHandles)
            {
                if (Win32.IsWindow(handle))
                {
                    Win32.ShowWindow(handle, Win32.SW_HIDE);
                }
            }

            _isHidden = true;
            _logger.LogInformation("Taskbar hidden (handles: {Count})", _taskbarHandles.Count);
            VisibilityChanged?.Invoke(true);
        }

        await Task.CompletedTask;
    }

    public async Task ShowAsync()
    {
        lock (_lock)
        {
            if (!_isHidden)
            {
                _logger.LogDebug("Taskbar already visible");
                return;
            }

            RefreshHandlesIfNeeded();

            foreach (var handle in _taskbarHandles)
            {
                if (Win32.IsWindow(handle))
                {
                    Win32.ShowWindow(handle, Win32.SW_SHOW);
                }
            }

            _isHidden = false;
            _logger.LogInformation("Taskbar shown (handles: {Count})", _taskbarHandles.Count);
            VisibilityChanged?.Invoke(false);
        }

        await Task.CompletedTask;
    }

    public async Task RefreshAndHideAsync()
    {
        lock (_lock)
        {
            _logger.LogInformation("Refreshing taskbar handles and re-hiding");
            CacheTaskbarHandles();

            foreach (var handle in _taskbarHandles)
            {
                if (Win32.IsWindow(handle))
                {
                    Win32.ShowWindow(handle, Win32.SW_HIDE);
                }
            }

            _isHidden = true;
            _logger.LogInformation("Taskbar re-hidden after refresh (handles: {Count})", _taskbarHandles.Count);
            VisibilityChanged?.Invoke(true);
        }

        await Task.CompletedTask;
    }

    private void CacheTaskbarHandles()
    {
        _taskbarHandles.Clear();

        var primary = Win32.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero)
        {
            _taskbarHandles.Add(primary);
            _logger.LogDebug("Found primary taskbar: 0x{Handle:X}", primary);
        }

        IntPtr secondary = IntPtr.Zero;
        while (true)
        {
            secondary = Win32.FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero)
                break;
            _taskbarHandles.Add(secondary);
            _logger.LogDebug("Found secondary taskbar: 0x{Handle:X}", secondary);
        }

        _logger.LogInformation("Cached {Count} taskbar handles", _taskbarHandles.Count);
    }

    private void ReadOriginalStates()
    {
        _originalStates.Clear();

        var abd = new Win32.APPBARDATA
        {
            cbSize = Marshal.SizeOf<Win32.APPBARDATA>()
        };

        var result = Win32.SHAppBarMessage(Win32.ABM_GETSTATE, ref abd);
        int state = result.ToInt32();
        _originalStates.Add(state);

        _logger.LogDebug("Original taskbar state: 0x{State:X}", state);
    }

    private void RefreshHandlesIfNeeded()
    {
        bool allValid = true;
        foreach (var handle in _taskbarHandles)
        {
            if (!Win32.IsWindow(handle))
            {
                allValid = false;
                break;
            }
        }

        if (!allValid)
        {
            _logger.LogWarning("Some taskbar handles invalid, re-caching");
            CacheTaskbarHandles();
        }
    }

    public void Dispose()
    {
        if (_isHidden)
        {
            ShowAsync().Wait(TimeSpan.FromSeconds(2));
        }
    }
}