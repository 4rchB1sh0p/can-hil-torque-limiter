using HilTorqueLimiter.Core.Can;
using HilTorqueLimiter.Core.Control;
using HilTorqueLimiter.Core.Models;
using HilTorqueLimiter.Core.Visualization;

namespace HilTorqueLimiter.Tests;

internal static class Program
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 7, 0, 0, TimeSpan.Zero);

    public static int Main()
    {
        (string Name, Action Test)[] tests =
        [
            ("Normal grip preserves full torque", NormalGripPreservesFullTorque),
            ("Debounce triggers limiting", DebounceTriggersLimiting),
            ("Hysteresis prevents chatter and releases", HysteresisPreventsChatter),
            ("Low speed inhibits intervention", LowSpeedInhibitsIntervention),
            ("Stale input enters and recovers from fault", StaleInputFaultRecovery),
            ("Wheel-speed CAN frame uses documented scaling", WheelFrameScaling),
            ("Torque command application CRC detects tampering", TorqueFrameCrc),
            ("UDP gateway envelope round-trips", UdpEnvelopeRoundTrip),
            ("ASCII frames keep a fixed size", AsciiFramesKeepFixedSize),
            ("ASCII frame highlights the active state", AsciiFrameHighlightsState),
            ("ASCII wheel-spin smoke follows slip", AsciiSmokeFollowsSlip),
            ("ASCII fault banner and CAN bytes are shown", AsciiFaultBannerAndCanBytes),
        ];

        int failures = 0;
        foreach ((string name, Action test) in tests)
        {
            try
            {
                test();
                Console.WriteLine($"PASS  {name}");
            }
            catch (Exception exception)
            {
                failures++;
                Console.Error.WriteLine($"FAIL  {name}: {exception.Message}");
            }
        }

        Console.WriteLine($"Result: {tests.Length - failures}/{tests.Length} passed");
        return failures == 0 ? 0 : 1;
    }

    private static void NormalGripPreservesFullTorque()
    {
        TorqueLimiter limiter = CreateLimiter();
        TorqueLimitCommand command = limiter.Evaluate(Sample(1, 20.0, 0.03), Now);
        AssertEqual(LimiterState.Normal, command.State);
        AssertNear(100.0, command.TorqueLimitPercent);
    }

    private static void DebounceTriggersLimiting()
    {
        TorqueLimiter limiter = CreateLimiter();
        AssertEqual(LimiterState.Normal, limiter.Evaluate(Sample(1, 20.0, 0.20), Now).State);
        TorqueLimitCommand command = limiter.Evaluate(Sample(2, 20.0, 0.20), Now);
        AssertEqual(LimiterState.Limiting, command.State);
        AssertTrue(command.TorqueLimitPercent < 100.0, "Expected a torque reduction.");
    }

    private static void HysteresisPreventsChatter()
    {
        TorqueLimiter limiter = CreateLimiter();
        _ = limiter.Evaluate(Sample(1, 20.0, 0.20), Now);
        _ = limiter.Evaluate(Sample(2, 20.0, 0.20), Now);
        AssertEqual(LimiterState.Limiting, limiter.Evaluate(Sample(3, 20.0, 0.10), Now).State);
        AssertEqual(LimiterState.Limiting, limiter.Evaluate(Sample(4, 20.0, 0.05), Now).State);
        AssertEqual(LimiterState.Normal, limiter.Evaluate(Sample(5, 20.0, 0.05), Now).State);
    }

    private static void LowSpeedInhibitsIntervention()
    {
        TorqueLimiter limiter = CreateLimiter();
        _ = limiter.Evaluate(Sample(1, 1.0, 1.00), Now);
        TorqueLimitCommand command = limiter.Evaluate(Sample(2, 1.0, 1.00), Now);
        AssertEqual(LimiterState.Normal, command.State);
        AssertNear(100.0, command.TorqueLimitPercent);
    }

    private static void StaleInputFaultRecovery()
    {
        TorqueLimiter limiter = CreateLimiter();
        TelemetrySample stale = Sample(1, 20.0, 0.02) with { Timestamp = Now - TimeSpan.FromSeconds(1) };
        TorqueLimitCommand fault = limiter.Evaluate(stale, Now);
        AssertEqual(LimiterState.Fault, fault.State);
        AssertNear(0.0, fault.TorqueLimitPercent);
        AssertEqual(LimiterState.Fault, limiter.Evaluate(Sample(2, 20.0, 0.02), Now).State);
        AssertEqual(LimiterState.Normal, limiter.Evaluate(Sample(3, 20.0, 0.02), Now).State);
    }

    private static void WheelFrameScaling()
    {
        TelemetrySample sample = new(
            1,
            Now,
            10.0,
            new WheelSpeeds(1.00, 2.00, 3.00, 4.00),
            0.5,
            "test");
        CanFrame frame = CanProtocol.EncodeWheelSpeeds(sample);
        AssertEqual(CanProtocol.WheelSpeedsId, frame.Identifier);
        AssertSequenceEqual([100, 0, 200, 0, 44, 1, 144, 1], frame.Data);
    }

    private static void TorqueFrameCrc()
    {
        TorqueLimitCommand command = new(7, Now, LimiterState.Limiting, 75.0, 25.0, 0.2, 0.18, true, "test");
        CanFrame frame = CanProtocol.EncodeTorqueLimit(command);
        AssertTrue(CanProtocol.HasValidApplicationCrc(frame), "Expected valid CRC.");
        frame.Data[3] ^= 0x01;
        AssertTrue(!CanProtocol.HasValidApplicationCrc(frame), "Tampering should invalidate CRC.");
    }

    private static void UdpEnvelopeRoundTrip()
    {
        CanFrame expected = new(0x321, [1, 2, 3, 4, 5]);
        byte[] packet = UdpCanEnvelope.Encode(expected);
        AssertTrue(UdpCanEnvelope.TryDecode(packet, out CanFrame? actual), "Envelope should decode.");
        AssertTrue(actual is not null, "Decoded frame is null.");
        AssertEqual(expected.Identifier, actual!.Identifier);
        AssertSequenceEqual(expected.Data, actual.Data);
        packet[12] ^= 0x80;
        AssertTrue(!UdpCanEnvelope.TryDecode(packet, out _), "Corrupted envelope should fail CRC.");
    }

    private static void AsciiFramesKeepFixedSize()
    {
        TorqueLimiter limiter = CreateLimiter();
        AsciiAnimationRenderer renderer = new(new LimiterConfig());
        for (uint sequence = 1; sequence <= AsciiAnimationRenderer.HistoryLength + 10; sequence++)
        {
            double slip = sequence % 20 < 10 ? 0.02 : 0.35;
            IReadOnlyList<AsciiLine> frame = RenderFrame(renderer, limiter, Sample(sequence, 5.0 + sequence, slip));
            AssertEqual(AsciiAnimationRenderer.FrameHeight, frame.Count);
            foreach (AsciiLine line in frame)
            {
                AssertTrue(line.Length <= AsciiAnimationRenderer.Width, $"Line too wide ({line.Length}): {line}");
                AssertEqual(line.Length, line.ToString().Length);
            }
        }
    }

    private static void AsciiFrameHighlightsState()
    {
        TorqueLimiter limiter = CreateLimiter();
        AsciiAnimationRenderer renderer = new(new LimiterConfig());
        string normal = FrameText(RenderFrame(renderer, limiter, Sample(1, 20.0, 0.30)));
        string limiting = FrameText(RenderFrame(renderer, limiter, Sample(2, 20.0, 0.30)));
        AssertTrue(normal.Contains("[> NORMAL <]", StringComparison.Ordinal), "Normal state should be highlighted.");
        AssertTrue(limiting.Contains("[> LIMITING <]", StringComparison.Ordinal), "Limiting state should be highlighted.");
        AssertTrue(limiting.Contains("TRACTION LIMIT ACTIVE", StringComparison.Ordinal), "Limiting banner expected.");
        AssertTrue(!limiting.Contains("[> NORMAL <]", StringComparison.Ordinal), "Only one state may be highlighted.");
    }

    private static void AsciiSmokeFollowsSlip()
    {
        AsciiAnimationRenderer renderer = new(new LimiterConfig());
        string grip = FrameText(RenderFrame(renderer, CreateLimiter(), Sample(1, 20.0, 0.02)));
        string spin = FrameText(RenderFrame(renderer, CreateLimiter(), Sample(2, 20.0, 0.35)));
        AssertTrue(!grip.Contains('~', StringComparison.Ordinal), "No smoke expected with grip.");
        AssertTrue(spin.Contains('~', StringComparison.Ordinal), "Smoke expected under wheel spin.");
    }

    private static void AsciiFaultBannerAndCanBytes()
    {
        TorqueLimiter limiter = CreateLimiter();
        AsciiAnimationRenderer renderer = new(new LimiterConfig());
        TelemetrySample stale = Sample(1, 20.0, 0.02) with { Timestamp = Now - TimeSpan.FromSeconds(1) };
        TorqueLimitCommand command = limiter.Evaluate(stale, Now);
        CanFrame torqueFrame = CanProtocol.EncodeTorqueLimit(command);
        string text = FrameText(renderer.Render(stale, command, [CanProtocol.EncodeWheelSpeeds(stale), torqueFrame]));
        AssertTrue(text.Contains("!! FAULT:", StringComparison.Ordinal), "Fault banner expected.");
        AssertTrue(text.Contains("[> FAULT <]", StringComparison.Ordinal), "Fault state should be highlighted.");
        string bytes = string.Join(' ', torqueFrame.Data.Select(value => value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
        AssertTrue(text.Contains("0x200 torque limit [8] " + bytes, StringComparison.Ordinal), "Torque CAN bytes expected.");
    }

    private static IReadOnlyList<AsciiLine> RenderFrame(AsciiAnimationRenderer renderer, TorqueLimiter limiter, TelemetrySample sample)
    {
        TorqueLimitCommand command = limiter.Evaluate(sample, Now);
        return renderer.Render(sample, command, [CanProtocol.EncodeWheelSpeeds(sample), CanProtocol.EncodeTorqueLimit(command)]);
    }

    private static string FrameText(IReadOnlyList<AsciiLine> frame) => string.Join('\n', frame.Select(line => line.ToString()));

    private static TorqueLimiter CreateLimiter() => new(new LimiterConfig
    {
        FilterAlpha = 1.0,
        ActivationSamples = 2,
        ReleaseSamples = 2,
        FaultRecoverySamples = 2,
        MaximumReductionRisePerSample = 100.0,
        MaximumReductionFallPerSample = 100.0,
    });

    private static TelemetrySample Sample(uint sequence, double vehicleSpeed, double slip)
    {
        double drivenSpeed = vehicleSpeed * (1.0 + slip);
        return new TelemetrySample(
            sequence,
            Now,
            vehicleSpeed,
            new WheelSpeeds(vehicleSpeed, vehicleSpeed, drivenSpeed, drivenSpeed),
            0.7,
            "test");
    }

    private static void AssertNear(double expected, double actual, double tolerance = 0.0001)
    {
        if (Math.Abs(expected - actual) > tolerance)
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertEqual<T>(T expected, T actual) where T : notnull
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    private static void AssertSequenceEqual(IReadOnlyList<byte> expected, IReadOnlyList<byte> actual)
    {
        if (!expected.SequenceEqual(actual))
        {
            throw new InvalidOperationException($"Expected {Convert.ToHexString(expected.ToArray())}, got {Convert.ToHexString(actual.ToArray())}.");
        }
    }
}
