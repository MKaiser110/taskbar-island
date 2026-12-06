using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Serilog;

using TaskbarIsland.Core.Interfaces;

namespace TaskbarIsland.Watchdog;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskbarIsland", "logs", "watchdog-.txt"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        try
        {
            Log.Information("Watchdog starting...");

            var host = Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<IHeartbeatService, HeartbeatServer>();
                    services.AddHostedService<WatchdogService>();
                })
                .Build();

            await host.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Watchdog terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}

internal sealed class HeartbeatServer : IHeartbeatService, IHostedService, IDisposable
{
    private readonly ILogger<HeartbeatServer> _logger;
    private NamedPipeServerStream? _pipeServer;
    private Thread? _listenThread;
    private CancellationTokenSource? _cts;
    private DateTime _lastHeartbeat = DateTime.MinValue;
    private readonly object _lock = new();

    public HeartbeatServer(ILogger<HeartbeatServer> logger)
    {
        _logger = logger;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _pipeServer = new NamedPipeServerStream(
            "TaskbarIsland_Heartbeat",
            PipeDirection.In,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);

        _listenThread = new Thread(ListenLoop) { IsBackground = true, Name = "HeartbeatListener" };
        _listenThread.Start();

        _logger.LogInformation("Heartbeat server started");
    }

    public void Stop()
    {
        _cts?.Cancel();
        _pipeServer?.Dispose();
        _listenThread?.Join(TimeSpan.FromSeconds(2));
        _logger.LogInformation("Heartbeat server stopped");
    }

    public void Beat()
    {
        lock (_lock)
        {
            _lastHeartbeat = DateTime.UtcNow;
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Start();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Stop();
        return Task.CompletedTask;
    }

    private void ListenLoop()
    {
        try
        {
            _pipeServer!.WaitForConnection();
            _logger.LogInformation("Main app connected to heartbeat pipe");

            using var reader = new StreamReader(_pipeServer, Encoding.UTF8, leaveOpen: true);

            while (!_cts!.Token.IsCancellationRequested)
            {
                var line = reader.ReadLine();
                if (line == "ALIVE")
                {
                    lock (_lock)
                    {
                        _lastHeartbeat = DateTime.UtcNow;
                    }
                }
                else if (line == null)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (!_cts!.Token.IsCancellationRequested)
        {
            _logger.LogError(ex, "Heartbeat listen error");
        }
    }

    public void Dispose()
    {
        Stop();
    }
}

internal sealed class WatchdogService : IHostedService, IDisposable
{
    private readonly ILogger<WatchdogService> _logger;
    private readonly IHeartbeatService _heartbeat;
    private Timer? _checkTimer;
    private bool _disposed;

    public WatchdogService(ILogger<WatchdogService> logger, IHeartbeatService heartbeat)
    {
        _logger = logger;
        _heartbeat = heartbeat;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Watchdog service starting...");
        _checkTimer = new Timer(CheckHeartbeat, null, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(2));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _checkTimer?.Dispose();
        _checkTimer = null;
        _logger.LogInformation("Watchdog service stopped");
        return Task.CompletedTask;
    }

    private void CheckHeartbeat(object? state)
    {
        if (_heartbeat is HeartbeatServer server)
        {
            var lastBeat = GetLastHeartbeat(server);
            var elapsed = DateTime.UtcNow - lastBeat;

            if (elapsed > TimeSpan.FromSeconds(6))
            {
                _logger.LogWarning("Heartbeat timeout ({Elapsed}s) - restoring taskbar", elapsed.TotalSeconds);
                RestoreTaskbar();
            }
        }
    }

    private DateTime GetLastHeartbeat(HeartbeatServer server)
    {
        var field = typeof(HeartbeatServer).GetField("_lastHeartbeat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (DateTime?)field?.GetValue(server) ?? DateTime.MinValue;
    }

    private void RestoreTaskbar()
    {
        try
        {
            _logger.LogInformation("Restoring taskbar via EnumWindows...");

            var handles = new List<IntPtr>();

            Win32.EnumWindows((hWnd, lParam) =>
            {
                var className = new StringBuilder(256);
                Win32.GetClassName(hWnd, className, className.Capacity);
                var name = className.ToString();

                if (name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd")
                {
                    if (IsExplorerProcess(hWnd))
                    {
                        handles.Add(hWnd);
                    }
                }
                return true;
            }, IntPtr.Zero);

            foreach (var handle in handles)
            {
                Win32.ShowWindow(handle, Win32.SW_SHOW);
                _logger.LogInformation("Restored taskbar handle: 0x{Handle:X}", handle);
            }

            var abd = new Win32.APPBARDATA
            {
                cbSize = Marshal.SizeOf<Win32.APPBARDATA>()
            };
            Win32.SHAppBarMessage(Win32.ABM_REMOVE, ref abd);
            _logger.LogInformation("AppBar unregistered via ABM_REMOVE");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore taskbar");
        }
    }

    private bool IsExplorerProcess(IntPtr hWnd)
    {
        try
        {
            Win32.GetWindowThreadProcessId(hWnd, out uint processId);
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _checkTimer?.Dispose();
            _disposed = true;
        }
    }
}