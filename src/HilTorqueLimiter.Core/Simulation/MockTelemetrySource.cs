using System.Runtime.CompilerServices;
using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Simulation;

/// <summary>Deterministic synthetic plant used to exercise normal, slip, recovery, and fault paths.</summary>
public sealed class MockTelemetrySource : ITelemetrySource
{
    private readonly SimulationScenario _scenario;
    private readonly int _sampleCount;
    private readonly TimeSpan _period;
    private readonly bool _realTime;

    public MockTelemetrySource(
        SimulationScenario scenario,
        int sampleCount,
        TimeSpan period,
        bool realTime)
    {
        if (sampleCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleCount));
        }

        if (period <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(period));
        }

        _scenario = scenario;
        _sampleCount = sampleCount;
        _period = period;
        _realTime = realTime;
    }

    public async IAsyncEnumerable<TelemetrySample> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        uint sequence = 0;
        for (int index = 0; index < _sampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_realTime && index > 0)
            {
                await Task.Delay(_period, cancellationToken).ConfigureAwait(false);
            }

            sequence++;
            yield return CreateSample(index, sequence);
        }
    }

    private TelemetrySample CreateSample(int index, uint sequence)
    {
        double speed = Math.Min(32.0, 7.0 + (0.22 * index));
        double ripple = 0.015 * Math.Sin(index * 0.47);
        double slip = Math.Max(0.0, ScenarioSlip(index) + ripple);
        double frontFactor = 1.0 + (0.004 * Math.Sin(index * 0.31));
        double rearLeftFactor = 1.0 + slip;
        double rearRightFactor = 1.0 + Math.Max(0.0, slip * 0.92);
        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        WheelSpeeds wheels = new(
            speed * frontFactor,
            speed * (2.0 - frontFactor),
            speed * rearLeftFactor,
            speed * rearRightFactor);

        if (ShouldInjectFault(index))
        {
            timestamp -= TimeSpan.FromSeconds(1);
        }

        return new TelemetrySample(
            sequence,
            timestamp,
            speed,
            wheels,
            0.72,
            $"mock:{_scenario}");
    }

    private double ScenarioSlip(int index) => _scenario switch
    {
        SimulationScenario.DryLaunch => index < 20 ? 0.05 * (index / 20.0) : 0.035,
        SimulationScenario.LowGripPatch => TriangularPatch(index, 15, 40, 75, 0.27),
        SimulationScenario.SensorFault => 0.025,
        SimulationScenario.FullDemonstration =>
            TriangularPatch(index, 25, 55, 95, 0.29) + TriangularPatch(index, 120, 138, 155, 0.18),
        _ => 0.0,
    };

    private bool ShouldInjectFault(int index) => _scenario switch
    {
        SimulationScenario.SensorFault => index == Math.Min(20, _sampleCount / 2),
        SimulationScenario.FullDemonstration => index == 112,
        _ => false,
    };

    private static double TriangularPatch(int index, int start, int peak, int end, double maximum)
    {
        if (index < start || index > end)
        {
            return 0.02;
        }

        if (index <= peak)
        {
            return 0.02 + ((maximum - 0.02) * (index - start) / Math.Max(1.0, peak - start));
        }

        return 0.02 + ((maximum - 0.02) * (end - index) / Math.Max(1.0, end - peak));
    }
}
