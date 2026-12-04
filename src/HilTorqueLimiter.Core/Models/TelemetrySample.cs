namespace HilTorqueLimiter.Core.Models;

/// <summary>Simulator-neutral input sample. SI units are mandatory at the boundary.</summary>
public sealed record TelemetrySample(
    uint Sequence,
    DateTimeOffset Timestamp,
    double VehicleSpeedMps,
    WheelSpeeds WheelSpeedsMps,
    double ThrottleNormalized,
    string Source);
