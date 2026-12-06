using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Island.Events;
using TaskbarIsland.Island.Interop;

namespace TaskbarIsland.Island.Services;

public interface IFullscreenDetector
{
    event Action<FullscreenStateChangedEvent>? FullscreenStateChanged;
    bool IsFullscreen { get; }
    string? CurrentFullscreenProcess { get; }
}

public sealed class FullscreenDetector : IFullscreenDetector, IHostedService, IDisposable
{
    private readonly ILogger<FullscreenDetector> _logger;
    private readonly FullscreenConfig _config;
    private readonly IDisplayService _displayService;
    private readonly Timer _timer;
    private bool _isFullscreen;
    private string? _currentProcess;
    private IntPtr _lastForegroundWindow;
    private readonly CancellationTokenSource _cts = new();
    private bool _disposed;

    public event Action<FullscreenStateChangedEvent>? FullscreenStateChanged;

    public bool IsFullscreen => _isFullscreen;
    public string? CurrentFullscreenProcess => _currentProcess;

    public FullscreenDetector(
        ILogger<FullscreenDetector> logger,
        IOptions<IslandConfig> config,
        IDisplayService displayService)
    {
        _logger = logger;
        _config = config.Value.Fullscreen;
        _displayService = displayService;

        _timer = new Timer(CheckFullscreen, null, Timeout.Infinite, Timeout.Infinite);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FullscreenDetector starting (interval: {Interval}ms)", _config.DetectionIntervalMs);
        _timer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(_config.DetectionIntervalMs));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FullscreenDetector stopping");
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        return Task.CompletedTask;
    }

    private void CheckFullscreen(object? state)
    {
        try
        {
            var foregroundWindow = Win32.GetForegroundWindow();
            if (foregroundWindow == IntPtr.Zero || foregroundWindow == _lastForegroundWindow)
                return;

            _lastForegroundWindow = foregroundWindow;

            var isFullscreen = IsWindowFullscreen(foregroundWindow);
            var processName = GetProcessName(foregroundWindow);
            var isExclusive = IsExclusiveFullscreen(foregroundWindow, processName);

            if (isFullscreen != _isFullscreen || processName != _currentProcess)
            {
                var oldState = _isFullscreen;
                _isFullscreen = isFullscreen;
                _currentProcess = isFullscreen ? processName : null;

                _logger.LogDebug("Fullscreen state changed: {OldState} -> {NewState} (Process: {Process}, Exclusive: {Exclusive})",
                    oldState, _isFullscreen, _currentProcess, isExclusive);

                var evt = new FullscreenStateChangedEvent
                {
                    IsFullscreen = _isFullscreen,
                    ProcessName = _currentProcess ?? string.Empty,
                    IsExclusive = isExclusive,
                    WindowHandle = foregroundWindow
                };

                FullscreenStateChanged?.Invoke(evt);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking fullscreen state");
        }
    }

    private bool IsWindowFullscreen(IntPtr hwnd)
    {
        try
        {
            if (!Win32.IsWindowVisible(hwnd))
                return false;

            var placement = new Win32.WINDOWPLACEMENT { Length = Marshal.SizeOf<Win32.WINDOWPLACEMENT>() };
            Win32.GetWindowPlacement(hwnd, ref placement);

            if (placement.ShowCmd == Win32.SW_MAXIMIZE)
            {
                var monitor = Win32.MonitorFromWindow(hwnd, Win32.MONITOR_DEFAULTTONEAREST);
                if (monitor != IntPtr.Zero)
                {
                    var monitorInfo = new Win32.MONITORINFO { cbSize = Marshal.SizeOf<Win32.MONITORINFO>() };
                    if (Win32.GetMonitorInfo(monitor, ref monitorInfo))
                    {
                        if (placement.NormalPosition.Left == monitorInfo.rcMonitor.Left &&
                            placement.NormalPosition.Top == monitorInfo.rcMonitor.Top &&
                            placement.NormalPosition.Right == monitorInfo.rcMonitor.Right &&
                            placement.NormalPosition.Bottom == monitorInfo.rcMonitor.Bottom)
                        {
                            return true;
                        }
                    }
                }
            }

            if (_config.DetectBorderless)
            {
                var exStyle = Win32.GetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE);
                var style = Win32.GetWindowLongPtr(hwnd, -16); // GWL_STYLE

                var isPopup = (style & 0x80000000) != 0; // WS_POPUP
                var noCaption = (style & 0x00C00000) == 0; // No WS_CAPTION

                if (isPopup && noCaption)
                {
                    Win32.GetWindowRect(hwnd, out var rect);
                    var monitor = Win32.MonitorFromWindow(hwnd, Win32.MONITOR_DEFAULTTONEAREST);
                    if (monitor != IntPtr.Zero)
                    {
                        var monitorInfo = new Win32.MONITORINFO { cbSize = Marshal.SizeOf<Win32.MONITORINFO>() };
                        if (Win32.GetMonitorInfo(monitor, ref monitorInfo))
                        {
                            if (rect.Left <= monitorInfo.rcMonitor.Left + 2 &&
                                rect.Top <= monitorInfo.rcMonitor.Top + 2 &&
                                rect.Right >= monitorInfo.rcMonitor.Right - 2 &&
                                rect.Bottom >= monitorInfo.rcMonitor.Bottom - 2)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private bool IsExclusiveFullscreen(IntPtr hwnd, string? processName)
    {
        if (string.IsNullOrEmpty(processName))
            return false;

        if (_config.ExcludedProcesses.Contains(processName, StringComparer.OrdinalIgnoreCase))
            return false;

        var knownExclusiveProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "javaw", "java", "minecraft", "roblox", "valorant", "leagueclient",
            "cs2", "csgo", "dota2", "overwatch", "apex", "fortnite", "pubg",
            "warzone", "bf2042", "bfv", "bf1", "cod", "mw2", "mw3", "bo6",
            "eldenring", "cyberpunk2077", "rdr2", "gtav", "fh5", "fh4",
            "acvalhalla", "acodyssey", "acorigins", "watchdogs2", "watchdogs3",
            "far cry", "fc6", "fc5", "fc4", "fc3", "tombraider", "shadowofthetombraider",
            "metroexodus", "control", "deathstranding", "horizonzerodawn",
            "godofwar", "spiderman", "spiderman2", "wolverine", "finalfantasy",
            "ffxiv", "ffxvi", "ff7remake", "persona5", "niereplicant", "nierautomata",
            "yakuza", "likeadragon", "judgment", "lostjudgment",
            "resident evil", "re4", "re8", "re2", "re3", "re7", "re2r", "re3r", "re4r",
            "devil may cry", "dmc5", "bayonetta", "astral chain", "nms", "nomanssky",
            "starfield", "skyrim", "fallout4", "fallout76", "outerworlds", "disco elysium",
            "baldur's gate 3", "bg3", "divinity original sin 2", "dos2",
            "path of exile", "poe", "diablo4", "diablo3", "diablo2r", "grim dawn",
            "hades", "hades2", "slay the spire", "monster train", "ftl",
            "factorio", "satisfactory", "dyson sphere", "dsp", "mindustry",
            "rimworld", "oxygen not included", "oni", "dwarf fortress", "df",
            "kenshi", "mount and blade", "bannerlord", "warband",
            "total war", "warhammer", "civ6", "civ5", "eu4", "ck3", "hoi4", "stellaris",
            "xcom", "xcom2", "phoenix point", "mutant year zero",
            "disco elysium", "pentiment", "norco", "citizen sleeper",
            "tunic", "elden ring", "sekiro", "dark souls", "ds1", "ds2", "ds3",
            "bloodborne", "demon's souls", "demons souls"
        };

        return knownExclusiveProcesses.Contains(processName);
    }

    private string? GetProcessName(IntPtr hwnd)
    {
        try
        {
            Win32.GetWindowThreadProcessId(hwnd, out var processId);
            if (processId == 0) return null;

            var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _timer.Dispose();
        _cts.Cancel();
        _cts.Dispose();
    }
}