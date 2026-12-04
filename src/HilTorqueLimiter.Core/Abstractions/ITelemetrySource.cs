using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Abstractions;

public interface ITelemetrySource
{
    IAsyncEnumerable<TelemetrySample> ReadAllAsync(CancellationToken cancellationToken);
}
