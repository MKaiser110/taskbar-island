using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shell;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using Serilog;

using TaskbarIsland.Calendar;
using TaskbarIsland.Config;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Dock;
using TaskbarIsland.Island.Extensions;
using TaskbarIsland.Island.Services;
using TaskbarIsland.Shell.Services;
using TaskbarIsland.Widgets;

namespace TaskbarIsland.App;

public partial class App : Application
{
    private IHost? _host;
    private Mutex? _singleInstanceMutex;
    private const string MutexName = "Global\\TaskbarIsland_Singleton";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        System.Diagnostics.Debug.WriteLine("OnStartup called");
        Log.Information("OnStartup called");

        if (!TryAcquireSingleInstance())
        {
            MessageBox.Show("TaskbarIsland is already running.", "TaskbarIsland", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        SetupDpiAwareness();
        ConfigureLogging();
        RegisterGlobalExceptionHandlers();
        RegisterSessionEndingHandler();
        BuildHost();

        // Start host on background thread to avoid blocking UI thread
        _ = Task.Run(async () =>
        {
            await _host!.StartAsync();
            Log.Information("Host started");

            // Hide taskbar after host starts
            await _host.Services.GetRequiredService<ITaskbarVisibilityService>().HideAsync();
            Log.Information("Taskbar hidden");

            // Initialize island on UI thread
            await Dispatcher.InvokeAsync(async () =>
            {
                var islandService = _host.Services.GetRequiredService<IIslandService>();
                await islandService.StartAsync();
                Log.Information("Island overlay started");
            });

            // Show dock on UI thread
            await Dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    await Task.Delay(500); // Wait for shell to be ready

                    var dockWindow = _host!.Services.GetRequiredService<DockWindow>();
                    var configService = _host!.Services.GetRequiredService<IConfigService>();

                    // Wait for config to load
                    while (configService.Current == null)
                    {
                        await Task.Delay(50);
                    }

                    dockWindow.Show();
                    Log.Information("Dock window shown");
                }
                catch (Exception ex)
                {
                    Log.Fatal(ex, "Failed to show dock window");
                }
            });
        });

        System.Diagnostics.Debug.WriteLine("OnStartup completed");
        Log.Information("OnStartup completed");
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

    private void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            Log.Fatal(ex, "Unhandled exception (AppDomain): {Message}", ex?.Message);
            RestoreTaskbarOnExit();
        };

        TaskScheduler.UnobservedTaskException += (sender, args) =>
        {
            Log.Fatal(args.Exception, "Unobserved task exception: {Message}", args.Exception.Message);
            args.SetObserved();
            RestoreTaskbarOnExit();
        };

        DispatcherUnhandledException += (sender, args) =>
        {
            Log.Fatal(args.Exception, "Dispatcher unhandled exception: {Message}", args.Exception.Message);
            args.Handled = true;
            RestoreTaskbarOnExit();
            Shutdown();
        };
    }

    private void RegisterSessionEndingHandler()
    {
        SystemEvents.SessionEnding += (sender, args) =>
        {
            Log.Information("Session ending (reason: {Reason}) - restoring taskbar", args.Reason);
            RestoreTaskbarOnExit();
        };
    }

    private void BuildHost()
    {
        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                // Core services
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IDisplayService, TaskbarIsland.Shell.Services.DisplayService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IAppBarService, TaskbarIsland.Shell.Services.AppBarService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.ITaskbarVisibilityService, TaskbarIsland.Shell.Services.TaskbarVisibilityService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IHeartbeatService, TaskbarIsland.Shell.Services.HeartbeatService>();
                services.AddSingleton<TaskbarIsland.Core.Interfaces.IEventBus, TaskbarIsland.Core.Interfaces.ChannelEventBus>();

                // Phase 2 services
                services.AddConfigService();
                services.AddCalendarServices();
                services.AddWidgetServices();
                services.AddDockServices();

                // Phase 3 services
                services.AddIslandServices();

                // Hosted services
                services.AddHostedService<ShellHostedService>();
            })
            .ConfigureLogging(logging =>
            {
                logging.AddSerilog();
            })
            .Build();

        Log.Information("Host built. Registered hosted services: {Count}", _host.Services.GetServices<IHostedService>().Count());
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

internal sealed class ShellHostedService : IHostedService, IDisposable
{
    private readonly ILogger<ShellHostedService> _logger;
    private readonly IAppBarService _appBarService;
    private readonly ITaskbarVisibilityService _visibilityService;
    private readonly IHeartbeatService _heartbeatService;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IDisplayService _displayService;
    private ShellWindowsWatcher? _shellWindowsWatcher;

    public ShellHostedService(
        ILogger<ShellHostedService> logger,
        IAppBarService appBarService,
        ITaskbarVisibilityService visibilityService,
        IHeartbeatService heartbeatService,
        IHostApplicationLifetime lifetime,
        IDisplayService displayService)
    {
        _logger = logger;
        _appBarService = appBarService;
        _visibilityService = visibilityService;
        _heartbeatService = heartbeatService;
        _lifetime = lifetime;
        _displayService = displayService;
        Log.Information("ShellHostedService constructed");
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Log.Information("Shell service starting...");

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

        _shellWindowsWatcher = new ShellWindowsWatcher(_logger, _visibilityService, _appBarService, _displayService);
        _shellWindowsWatcher.Start();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Shell service stopping...");
        _shellWindowsWatcher?.Dispose();
        _heartbeatService.Stop();
        await _appBarService.UnregisterAsync();
    }

    private void OnStopping()
    {
        _logger.LogInformation("Application stopping - restoring taskbar");
        _visibilityService.ShowAsync().Wait(TimeSpan.FromSeconds(3));
    }

    public void Dispose()
    {
        _shellWindowsWatcher?.Dispose();
    }
}

internal sealed class ShellWindowsWatcher : IDisposable
{
    private readonly Microsoft.Extensions.Logging.ILogger _logger;
    private readonly ITaskbarVisibilityService _visibilityService;
    private readonly IAppBarService _appBarService;
    private readonly IDisplayService _displayService;
    private dynamic? _shellWindows;
    private bool _disposed;

    public ShellWindowsWatcher(
        Microsoft.Extensions.Logging.ILogger logger,
        ITaskbarVisibilityService visibilityService,
        IAppBarService appBarService,
        IDisplayService displayService)
    {
        _logger = logger;
        _visibilityService = visibilityService;
        _appBarService = appBarService;
        _displayService = displayService;
    }

    public void Start()
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType != null)
            {
                _shellWindows = Activator.CreateInstance(shellType);
                if (_shellWindows != null)
                {
                    var eventsType = _shellWindows.GetType();
                    var windowRegistered = eventsType.GetEvent("WindowRegistered");
                    var windowRevoked = eventsType.GetEvent("WindowRevoked");

                    if (windowRegistered != null)
                    {
                        var handler = new Action<object, dynamic>((sender, e) => OnWindowRegistered(e));
                        windowRegistered.AddEventHandler(_shellWindows, Delegate.CreateDelegate(windowRegistered.EventHandlerType!, handler.Target, handler.Method));
                    }

                    if (windowRevoked != null)
                    {
                        var handler = new Action<object, dynamic>((sender, e) => OnWindowRevoked(e));
                        windowRevoked.AddEventHandler(_shellWindows, Delegate.CreateDelegate(windowRevoked.EventHandlerType!, handler.Target, handler.Method));
                    }

                    _logger.LogInformation("ShellWindows watcher started");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start ShellWindows watcher");
        }
    }

    private void OnWindowRegistered(dynamic window)
    {
        try
        {
            var hwnd = (IntPtr)window.HWND;
            var className = GetWindowClassName(hwnd);
            if (className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd")
            {
                _logger.LogInformation("Explorer taskbar window registered: {ClassName} (HWND: 0x{HWND:X})", className, hwnd);
                if (_visibilityService.IsHidden)
                {
                    _logger.LogInformation("Taskbar was hidden, re-hiding new taskbar window");
                    _visibilityService.HideAsync().Wait(TimeSpan.FromSeconds(2));
                    var monitor = _displayService.GetPrimaryMonitor();
                    _appBarService.SetPositionAsync(monitor.WorkArea).Wait(TimeSpan.FromSeconds(2));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error handling WindowRegistered");
        }
    }

    private void OnWindowRevoked(dynamic window)
    {
        try
        {
            var hwnd = (IntPtr)window.HWND;
            var className = GetWindowClassName(hwnd);
            if (className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd")
            {
                _logger.LogInformation("Explorer taskbar window revoked: {ClassName} (HWND: 0x{HWND:X})", className, hwnd);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error handling WindowRevoked");
        }
    }

    private string GetWindowClassName(IntPtr hwnd)
    {
        var sb = new System.Text.StringBuilder(256);
        TaskbarIsland.Shell.Interop.Win32.GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                if (_shellWindows != null)
                {
                    var eventsType = _shellWindows.GetType();
                    var windowRegistered = eventsType.GetEvent("WindowRegistered");
                    var windowRevoked = eventsType.GetEvent("WindowRevoked");
                }
            }
            catch
            {
            }
            _disposed = true;
        }
    }
}