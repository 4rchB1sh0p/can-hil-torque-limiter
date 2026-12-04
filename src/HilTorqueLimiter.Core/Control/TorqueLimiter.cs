using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Control;

/// <summary>
/// Deterministic rear-driven-wheel traction limiter with filtering, debounce,
/// hysteresis, rate limiting, freshness checks, and latched fault recovery.
/// </summary>
public sealed class TorqueLimiter
{
    private readonly LimiterConfig _config;
    private readonly TelemetryValidator _validator;
    private uint? _previousSequence;
    private double _filteredSlip;
    private bool _filterInitialized;
    private bool _limitingLatched;
    private bool _faultLatched;
    private int _activationCount;
    private int _releaseCount;
    private int _faultRecoveryCount;
    private double _appliedReduction;

    public TorqueLimiter(LimiterConfig config)
    {
        config.Validate();
        _config = config;
        _validator = new TelemetryValidator(config);
    }

    public TorqueLimitCommand Evaluate(TelemetrySample sample, DateTimeOffset now)
    {
        ValidationResult validation = _validator.Validate(sample, now, _previousSequence);
        _previousSequence = sample.Sequence;

        if (!validation.IsValid)
        {
            EnterFault();
            return CreateCommand(sample, LimiterState.Fault, 0.0, 0.0, false, validation.Reason);
        }

        if (_faultLatched)
        {
            _faultRecoveryCount++;
            if (_faultRecoveryCount < _config.FaultRecoverySamples)
            {
                return CreateCommand(sample, LimiterState.Fault, 0.0, 0.0, true, "Fault recovery validation");
            }

            ResetAfterFaultRecovery();
        }

        double rawSlip = CalculateDrivenWheelSlip(sample);
        _filteredSlip = _filterInitialized
            ? (_config.FilterAlpha * rawSlip) + ((1.0 - _config.FilterAlpha) * _filteredSlip)
            : rawSlip;
        _filterInitialized = true;

        bool enabled = sample.VehicleSpeedMps >= _config.MinimumVehicleSpeedMps &&
            sample.ThrottleNormalized >= _config.MinimumThrottle;

        if (!enabled)
        {
            _activationCount = 0;
            _releaseCount++;
            if (_releaseCount >= _config.ReleaseSamples)
            {
                _limitingLatched = false;
            }
        }
        else
        {
            UpdateLatch();
        }

        double targetReduction = _limitingLatched
            ? Math.Clamp(
                _config.BaseReductionPercent +
                    (_config.GainPercentPerSlipRatio * Math.Max(0.0, _filteredSlip - _config.EnterSlipRatio)),
                0.0,
                _config.MaximumReductionPercent)
            : 0.0;

        _appliedReduction = RateLimit(_appliedReduction, targetReduction);
        LimiterState state = _limitingLatched
            ? LimiterState.Limiting
            : _appliedReduction > 0.001
                ? LimiterState.Releasing
                : LimiterState.Normal;

        string reason = !enabled
            ? "Inhibited below speed or throttle enable condition"
            : state switch
            {
                LimiterState.Limiting => "Driven-wheel slip above intervention threshold",
                LimiterState.Releasing => "Controlled torque restoration",
                _ => "Slip within normal band",
            };

        return CreateCommand(
            sample,
            state,
            Math.Clamp(100.0 - _appliedReduction, 0.0, 100.0),
            rawSlip,
            true,
            reason);
    }

    private double CalculateDrivenWheelSlip(TelemetrySample sample)
    {
        double reference = Math.Max(Math.Abs(sample.VehicleSpeedMps), _config.SlipDenominatorFloorMps);
        double left = (sample.WheelSpeedsMps.RearLeft - sample.VehicleSpeedMps) / reference;
        double right = (sample.WheelSpeedsMps.RearRight - sample.VehicleSpeedMps) / reference;
        return Math.Clamp(Math.Max(left, right), -1.0, 3.0);
    }

    private void UpdateLatch()
    {
        if (!_limitingLatched)
        {
            _releaseCount = 0;
            _activationCount = _filteredSlip >= _config.EnterSlipRatio ? _activationCount + 1 : 0;
            if (_activationCount >= _config.ActivationSamples)
            {
                _limitingLatched = true;
                _activationCount = 0;
            }

            return;
        }

        _activationCount = 0;
        _releaseCount = _filteredSlip <= _config.ExitSlipRatio ? _releaseCount + 1 : 0;
        if (_releaseCount >= _config.ReleaseSamples)
        {
            _limitingLatched = false;
            _releaseCount = 0;
        }
    }

    private double RateLimit(double current, double target)
    {
        if (target > current)
        {
            return Math.Min(target, current + _config.MaximumReductionRisePerSample);
        }

        return Math.Max(target, current - _config.MaximumReductionFallPerSample);
    }

    private void EnterFault()
    {
        _faultLatched = true;
        _faultRecoveryCount = 0;
        _limitingLatched = false;
        _activationCount = 0;
        _releaseCount = 0;
        _appliedReduction = 100.0;
    }

    private void ResetAfterFaultRecovery()
    {
        _faultLatched = false;
        _faultRecoveryCount = 0;
        _filterInitialized = false;
        _filteredSlip = 0.0;
        _appliedReduction = 0.0;
    }

    private TorqueLimitCommand CreateCommand(
        TelemetrySample sample,
        LimiterState state,
        double torqueLimit,
        double rawSlip,
        bool inputValid,
        string reason) =>
        new(
            sample.Sequence,
            sample.Timestamp,
            state,
            torqueLimit,
            100.0 - torqueLimit,
            rawSlip,
            _filteredSlip,
            inputValid,
            reason);
}
