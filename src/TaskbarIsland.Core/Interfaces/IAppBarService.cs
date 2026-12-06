using System;

using TaskbarIsland.Core.Models;

namespace TaskbarIsland.Core.Interfaces;

public interface IAppBarService
{
    Task RegisterAsync(AppBarEdge edge, int monitorIndex = 0);
    Task SetPositionAsync(Rect bounds);
    Task UnregisterAsync();
    event Action<Rect>? WorkAreaChanged;
}

public interface ITaskbarVisibilityService
{
    Task HideAsync();
    Task ShowAsync();
    bool IsHidden { get; }
    event Action<bool>? VisibilityChanged;
    Task RefreshAndHideAsync();
}

public interface IDisplayService
{
    IReadOnlyList<MonitorInfo> GetMonitors();
    MonitorInfo GetPrimaryMonitor();
}

public interface IHeartbeatService
{
    void Start();
    void Stop();
    void Beat();
}