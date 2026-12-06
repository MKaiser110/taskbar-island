using System;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TaskbarIsland.Core.Interfaces;

namespace TaskbarIsland.Watchdog;

internal sealed class HeartbeatClient : IHeartbeatService, IHostedService, IDisposable
{
    private readonly ILogger<HeartbeatClient> _logger;
    private readonly string _pipeName = "TaskbarIsland_Heartbeat";
    private NamedPipeClientStream? _pipeClient;
    private Timer? _timer;
    private bool _disposed;

    public HeartbeatClient(ILogger<HeartbeatClient> logger)
    {
        _logger = logger;
    }

    public void Start()
    {
        _timer = new Timer(async _ => await SendHeartbeatAsync(), null, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        _logger.LogInformation("Heartbeat client started");
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
        _pipeClient?.Dispose();
        _pipeClient = null;
        _logger.LogInformation("Heartbeat client stopped");
    }

    public void Beat()
    {
        _ = SendHeartbeatAsync();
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

    private async Task SendHeartbeatAsync()
    {
        try
        {
            if (_pipeClient == null || !_pipeClient.IsConnected)
            {
                _pipeClient?.Dispose();
                _pipeClient = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out);
                await _pipeClient.ConnectAsync(1000);
            }

            if (_pipeClient.IsConnected)
            {
                var data = Encoding.UTF8.GetBytes("ALIVE\n");
                await _pipeClient.WriteAsync(data);
                await _pipeClient.FlushAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Heartbeat send failed (expected if main app not running)");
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