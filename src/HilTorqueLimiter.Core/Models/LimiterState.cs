namespace HilTorqueLimiter.Core.Models;

public enum LimiterState : byte
{
    Normal = 0,
    Limiting = 1,
    Releasing = 2,
    Fault = 15,
}
