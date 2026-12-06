using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Interop;

namespace TaskbarIsland.Island.Services;

public interface IFlickUpDetector
{
    event Action? FlickUpDetected;
    event Action? FlickDownDetected;
}

public sealed class FlickUpDetector : IFlickUpDetector, IHostedService, IDisposable
{
    private readonly ILogger<FlickUpDetector> _logger;
    private readonly IslandConfig _config;
    private readonly IntPtr _hookHandle;
    private readonly Win32.HookProc _hookProc;
    private readonly List<(long Time, int Y)> _mousePositions = new();
    private readonly object _lock = new();
    private bool _enabled;
    private bool _disposed;

    public event Action? FlickUpDetected;
    public event Action? FlickDownDetected;

    public FlickUpDetector(
        ILogger<FlickUpDetector> logger,
        IOptions<IslandConfig> config)
    {
        _logger = logger;
        _config = config.Value;
        _enabled = _config.EnableFlickUpHide;

        _hookProc = HookCallback;
        _hookHandle = Win32.SetWindowsHookEx(Win32.WH_MOUSE_LL, _hookProc, Win32.GetModuleHandle(""), 0);

        if (_hookHandle == IntPtr.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            _logger.LogError("Failed to set mouse hook: {Error}", error);
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (!_enabled || _disposed || nCode < 0)
            return Win32.CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        if (wParam == (IntPtr)Win32.WM_MOUSEMOVE)
        {
            var hookStruct = Marshal.PtrToStructure<Win32.MSLLHOOKSTRUCT>(lParam);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            lock (_lock)
            {
                _mousePositions.Add((now, hookStruct.pt.Y));

                var cutoff = now - 500;
                _mousePositions.RemoveAll(p => p.Time < cutoff);

                if (_mousePositions.Count >= 5)
                {
                    var oldest = _mousePositions[0];
                    var newest = _mousePositions[^1];
                    var deltaTime = newest.Time - oldest.Time;
                    var deltaY = oldest.Y - newest.Y;

                    if (deltaTime > 0)
                    {
                        var velocity = (double)deltaY / deltaTime * 1000; // px/s

                        if (velocity > _config.FlickUpVelocityThreshold)
                        {
                            _logger.LogDebug("Flick up detected: velocity={Velocity}", velocity);
                            FlickUpDetected?.Invoke();
                            _mousePositions.Clear();
                        }
                        else if (velocity < -_config.FlickUpVelocityThreshold)
                        {
                            _logger.LogDebug("Flick down detected: velocity={Velocity}", velocity);
                            FlickDownDetected?.Invoke();
                            _mousePositions.Clear();
                        }
                    }
                }
            }
        }

        return Win32.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FlickUpDetector starting (enabled: {Enabled})", _enabled);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FlickUpDetector stopping");
        return Task.CompletedTask;
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (!enabled)
        {
            lock (_lock) _mousePositions.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_hookHandle != IntPtr.Zero)
        {
            Win32.UnhookWindowsHookEx(_hookHandle);
        }
    }
}