using System;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Core.Interfaces;

namespace TaskbarIsland.Shell.Services;

internal sealed class HeartbeatService : IHeartbeatService, IDisposable
{
    private readonly ILogger<HeartbeatService> _logger;
    private NamedPipeServerStream? _pipeServer;
    private Thread? _listenThread;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public HeartbeatService(ILogger<HeartbeatService> logger)
    {
        _logger = logger;
    }

    public void Start()
    {
        if (_disposed) return;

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
    }

    private void ListenLoop()
    {
        try
        {
            _pipeServer!.WaitForConnection();
            _logger.LogInformation("Watchdog connected to heartbeat pipe");

            using var reader = new StreamReader(_pipeServer, Encoding.UTF8, leaveOpen: true);

            while (!_cts!.Token.IsCancellationRequested)
            {
                var line = reader.ReadLine();
                if (line == "ALIVE")
                {
                }
                else if (line == null)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException) when (_cts!.Token.IsCancellationRequested)
        {
            // Pipe was closed during shutdown, ignore
        }
        catch (Exception ex) when (!_cts!.Token.IsCancellationRequested)
        {
            _logger.LogError(ex, "Heartbeat listen error");
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;
        }
    }
}