using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Can;

namespace HilTorqueLimiter.ConsoleApp.Infrastructure;

internal sealed class TextCanSink : ICanSink
{
    public ValueTask SendAsync(CanFrame frame, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        System.Console.WriteLine($"        CAN TX  id=0x{frame.Identifier:X3} dlc={frame.Data.Length} data={frame.ToHexString()}");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
