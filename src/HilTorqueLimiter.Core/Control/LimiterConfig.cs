namespace HilTorqueLimiter.Core.Control;

public sealed record LimiterConfig
{
    public double EnterSlipRatio { get; init; } = 0.12;
    public double ExitSlipRatio { get; init; } = 0.08;
    public int ActivationSamples { get; init; } = 3;
    public int ReleaseSamples { get; init; } = 5;
    public int FaultRecoverySamples { get; init; } = 3;
    public double FilterAlpha { get; init; } = 0.35;
    public double MinimumVehicleSpeedMps { get; init; } = 3.0;
    public double MinimumThrottle { get; init; } = 0.05;
    public double SlipDenominatorFloorMps { get; init; } = 1.0;
    public double BaseReductionPercent { get; init; } = 15.0;
    public double GainPercentPerSlipRatio { get; init; } = 150.0;
    public double MaximumReductionPercent { get; init; } = 65.0;
    public double MaximumReductionRisePerSample { get; init; } = 25.0;
    public double MaximumReductionFallPerSample { get; init; } = 5.0;
    public TimeSpan MaximumSampleAge { get; init; } = TimeSpan.FromMilliseconds(250);
    public TimeSpan MaximumFutureSkew { get; init; } = TimeSpan.FromMilliseconds(25);
    public double MaximumVehicleSpeedMps { get; init; } = 120.0;
    public double MaximumWheelSpeedMps { get; init; } = 160.0;

    public void Validate()
    {
        if (EnterSlipRatio <= 0 || ExitSlipRatio < 0 || ExitSlipRatio >= EnterSlipRatio)
        {
            throw new ArgumentOutOfRangeException(nameof(EnterSlipRatio), "Require 0 <= exit < enter.");
        }

        if (ActivationSamples < 1 || ReleaseSamples < 1 || FaultRecoverySamples < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ActivationSamples), "Sample counts must be positive.");
        }

        if (FilterAlpha <= 0 || FilterAlpha > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(FilterAlpha), "Filter alpha must be in (0, 1].");
        }

        if (MinimumVehicleSpeedMps < 0 || SlipDenominatorFloorMps <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumVehicleSpeedMps));
        }

        if (MinimumThrottle < 0 || MinimumThrottle > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumThrottle));
        }

        if (BaseReductionPercent < 0 || MaximumReductionPercent > 100 ||
            BaseReductionPercent > MaximumReductionPercent)
        {
            throw new ArgumentOutOfRangeException(nameof(BaseReductionPercent));
        }

        if (MaximumReductionRisePerSample <= 0 || MaximumReductionFallPerSample <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumReductionRisePerSample));
        }
    }
}
