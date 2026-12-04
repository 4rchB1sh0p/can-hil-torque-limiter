using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Can;

namespace HilTorqueLimiter.ConsoleApp.Infrastructure;

internal sealed class CompositeCanSink : ICanSink
{
    private readonly ICanSink[] _sinks;

    public CompositeCanSink(params ICanSink[] sinks)
    {
        _sinks = sinks;
    }

    public async ValueTask SendAsync(CanFrame frame, CancellationToken cancellationToken)
    {
        foreach (ICanSink sink in _sinks)
        {
            await sink.SendAsync(frame, cancellationToken).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (ICanSink sink in _sinks.Reverse())
        {
            await sink.DisposeAsync().ConfigureAwait(false);
        }
    }
}
