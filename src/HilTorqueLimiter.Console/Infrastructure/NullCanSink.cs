using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Can;

namespace HilTorqueLimiter.ConsoleApp.Infrastructure;

/// <summary>Discards frames. Used by the animation view, which shows the frames itself.</summary>
internal sealed class NullCanSink : ICanSink
{
    public ValueTask SendAsync(CanFrame frame, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
