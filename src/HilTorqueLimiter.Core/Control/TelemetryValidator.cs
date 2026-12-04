using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Control;

public sealed class TelemetryValidator
{
    private readonly LimiterConfig _config;

    public TelemetryValidator(LimiterConfig config)
    {
        _config = config;
    }

    public ValidationResult Validate(TelemetrySample sample, DateTimeOffset now, uint? previousSequence)
    {
        if (!IsFinite(sample.VehicleSpeedMps) || !IsFinite(sample.ThrottleNormalized) ||
            sample.WheelSpeedsMps.All.Any(speed => !IsFinite(speed)))
        {
            return ValidationResult.Invalid("Non-finite telemetry value");
        }

        if (sample.VehicleSpeedMps < 0 || sample.VehicleSpeedMps > _config.MaximumVehicleSpeedMps)
        {
            return ValidationResult.Invalid("Vehicle speed outside configured plausibility range");
        }

        if (sample.WheelSpeedsMps.All.Any(speed => speed < 0 || speed > _config.MaximumWheelSpeedMps))
        {
            return ValidationResult.Invalid("Wheel speed outside configured plausibility range");
        }

        if (sample.ThrottleNormalized < 0 || sample.ThrottleNormalized > 1)
        {
            return ValidationResult.Invalid("Throttle outside normalized range");
        }

        TimeSpan age = now - sample.Timestamp;
        if (age > _config.MaximumSampleAge)
        {
            return ValidationResult.Invalid("Stale telemetry sample");
        }

        if (age < -_config.MaximumFutureSkew)
        {
            return ValidationResult.Invalid("Telemetry timestamp is too far in the future");
        }

        if (previousSequence.HasValue && sample.Sequence == previousSequence.Value)
        {
            return ValidationResult.Invalid("Duplicate telemetry sequence");
        }

        return ValidationResult.Valid();
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
