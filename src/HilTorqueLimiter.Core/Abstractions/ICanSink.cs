using HilTorqueLimiter.Core.Can;

namespace HilTorqueLimiter.Core.Abstractions;

public interface ICanSink : IAsyncDisposable
{
    ValueTask SendAsync(CanFrame frame, CancellationToken cancellationToken);
}
