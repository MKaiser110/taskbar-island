using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Serilog;

using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Shell.Services;

namespace TaskbarIsland.App;

public partial class App : Application
{
    private IHost? _host;
    private Mutex? _singleInstanceMutex;
    private const string MutexName = "Global\\TaskbarIsland_Singleton";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!TryAcquireSingleInstance())
        {
            MessageBox.Show("TaskbarIsland is already running.", "TaskbarIsland", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        SetupDpiAwareness();
        ConfigureLogging();
        BuildHost();
        StartHost();

        _host!.Services.GetRequiredService<ITaskbarVisibilityService>().HideAsync().Wait(TimeSpan.FromSeconds(5));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        RestoreTaskbarOnExit();
        _host?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    private bool TryAcquireSingleInstance()
    {
        try
        {
            _singleInstanceMutex = new Mutex(true, MutexName, out bool createdNew);
            return createdNew;
        }
        catch
        {
            return false;
        }
    }

    private void SetupDpiAwareness()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                var result = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
                if (!result)
                {
                    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE);
                }
            }
            catch
            {
            }
        }
    }

    private void ConfigureLogging()
    {
        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaskbarIsland",
            "logs",
            "taskbarisland-.txt");

        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(logPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
            .WriteTo.Debug()
            .CreateLogger();
    }

    private void BuildHost()
    {
        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IDisplayService, TaskbarIsland.Shell.Services.DisplayService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IAppBarService, TaskbarIsland.Shell.Services.AppBarService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.ITaskbarVisibilityService, TaskbarIsland.Shell.Services.TaskbarVisibilityService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IHeartbeatService, TaskbarIsland.Shell.Services.HeartbeatService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IEventBus, TaskbarIsland.Core.Interfaces.ChannelEventBus>();
                services.AddHostedService<ShellHostedService>();
            })
            .Build();
    }

    private void StartHost()
    {
        _host!.Start();
    }

    private void RestoreTaskbarOnExit()
    {
        try
        {
            var visibilityService = _host?.Services.GetService<ITaskbarVisibilityService>();
            visibilityService?.ShowAsync().Wait(TimeSpan.FromSeconds(3));
        }
        catch
        {
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

    private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new(-4);
    private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE = new(-3);
}

internal sealed class ShellHostedService : IHostedService
{
    private readonly ILogger<ShellHostedService> _logger;
    private readonly IAppBarService _appBarService;
    private readonly ITaskbarVisibilityService _visibilityService;
    private readonly IHeartbeatService _heartbeatService;
    private readonly IHostApplicationLifetime _lifetime;

    public ShellHostedService(
        ILogger<ShellHostedService> logger,
        IAppBarService appBarService,
        ITaskbarVisibilityService visibilityService,
        IHeartbeatService heartbeatService,
        IHostApplicationLifetime lifetime)
    {
        _logger = logger;
        _appBarService = appBarService;
        _visibilityService = visibilityService;
        _heartbeatService = heartbeatService;
        _lifetime = lifetime;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Shell service starting...");

        _heartbeatService.Start();

        _lifetime.ApplicationStopping.Register(OnStopping);

        try
        {
            await _appBarService.RegisterAsync(TaskbarIsland.Core.Models.AppBarEdge.Bottom, 0);
            _logger.LogInformation("AppBar registered successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register AppBar");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Shell service stopping...");
        _heartbeatService.Stop();
        await _appBarService.UnregisterAsync();
    }

    private void OnStopping()
    {
        _logger.LogInformation("Application stopping - restoring taskbar");
        _visibilityService.ShowAsync().Wait(TimeSpan.FromSeconds(3));
    }
}