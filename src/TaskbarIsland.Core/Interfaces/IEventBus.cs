using System;
using System.Threading.Channels;

namespace TaskbarIsland.Core.Interfaces;

public interface IEvent
{
}

public interface IEventBus
{
    void Publish<T>(T @event) where T : IEvent;
    IDisposable Subscribe<T>(Action<T> handler) where T : IEvent;
}

public sealed class ChannelEventBus : IEventBus, IDisposable
{
    private readonly Channel<IEvent> _channel = Channel.CreateUnbounded<IEvent>(new UnboundedChannelOptions
    {
        SingleReader = false,
        SingleWriter = false,
        AllowSynchronousContinuations = true
    });

    private readonly List<IDisposable> _subscriptions = [];
    private readonly Task _processTask;
    private readonly CancellationTokenSource _cts = new();

    public ChannelEventBus()
    {
        _processTask = ProcessAsync(_cts.Token);
    }

    public void Publish<T>(T @event) where T : IEvent
    {
        _channel.Writer.TryWrite(@event);
    }

    public IDisposable Subscribe<T>(Action<T> handler) where T : IEvent
    {
        var subscription = new EventSubscription<T>(handler, _channel.Reader, _cts.Token);
        _subscriptions.Add(subscription);
        return subscription;
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        await foreach (var evt in _channel.Reader.ReadAllAsync(ct))
        {
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _channel.Writer.Complete();
        try
        {
            _processTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
        }
        foreach (var sub in _subscriptions)
        {
            sub.Dispose();
        }
        _cts.Dispose();
    }

    private sealed class EventSubscription<T> : IDisposable where T : IEvent
    {
        private readonly Action<T> _handler;
        private readonly ChannelReader<IEvent> _reader;
        private readonly CancellationToken _ct;
        private readonly Task _task;

        public EventSubscription(Action<T> handler, ChannelReader<IEvent> reader, CancellationToken ct)
        {
            _handler = handler;
            _reader = reader;
            _ct = ct;
            _task = RunAsync();
        }

        private async Task RunAsync()
        {
            await foreach (var evt in _reader.ReadAllAsync(_ct))
            {
                if (evt is T typed)
                {
                    _handler(typed);
                }
            }
        }

        public void Dispose()
        {
        }
    }
}