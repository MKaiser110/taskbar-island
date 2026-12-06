using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Core.Models;
using TaskbarIsland.Shell.Interop;

namespace TaskbarIsland.Shell.Services;

[SupportedOSPlatform("windows")]
internal sealed class DisplayService : IDisplayService
{
    private readonly ILogger<DisplayService> _logger;
    private readonly List<MonitorInfo> _monitors = [];

    public DisplayService(ILogger<DisplayService> logger)
    {
        _logger = logger;
        RefreshMonitors();
    }

    public IReadOnlyList<MonitorInfo> GetMonitors() => _monitors.AsReadOnly();

    public MonitorInfo GetPrimaryMonitor()
    {
        var primary = _monitors.FirstOrDefault(m => m.IsPrimary);
        return primary ?? _monitors.FirstOrDefault()!;
    }

    public void RefreshMonitors()
    {
        _monitors.Clear();

        var screens = System.Windows.Forms.Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            var screen = screens[i];
            var bounds = new Rect(screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Width, screen.Bounds.Height);
            var workArea = new Rect(screen.WorkingArea.X, screen.WorkingArea.Y, screen.WorkingArea.Width, screen.WorkingArea.Height);

            var monitorInfo = new MonitorInfo(
                Index: i,
                DeviceName: screen.DeviceName,
                Bounds: bounds,
                WorkArea: workArea,
                DpiScaleX: 1.0, // Will be updated with actual DPI
                DpiScaleY: 1.0,
                IsPrimary: screen.Primary
            );

            _monitors.Add(monitorInfo);
        }

        _logger.LogInformation("Detected {Count} monitors", _monitors.Count);
        foreach (var m in _monitors)
        {
            _logger.LogDebug("Monitor {Index}: {Name} {Bounds} Primary={Primary}", m.Index, m.DeviceName, m.Bounds, m.IsPrimary);
        }
    }
}