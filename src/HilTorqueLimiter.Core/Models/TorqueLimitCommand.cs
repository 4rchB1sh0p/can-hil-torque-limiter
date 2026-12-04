namespace HilTorqueLimiter.Core.Models;

/// <summary>Simulated command only; percentages are in the inclusive range 0..100.</summary>
public sealed record TorqueLimitCommand(
    uint Sequence,
    DateTimeOffset Timestamp,
    LimiterState State,
    double TorqueLimitPercent,
    double ReductionPercent,
    double RawSlipRatio,
    double FilteredSlipRatio,
    bool InputValid,
    string Reason);
