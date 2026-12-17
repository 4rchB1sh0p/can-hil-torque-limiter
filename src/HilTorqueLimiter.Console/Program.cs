using System.Globalization;
using System.Net;
using HilTorqueLimiter.ConsoleApp.Infrastructure;
using HilTorqueLimiter.ConsoleApp.Telemetry;
using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Can;
using HilTorqueLimiter.Core.Control;
using HilTorqueLimiter.Core.Models;
using HilTorqueLimiter.Core.Simulation;
using HilTorqueLimiter.Core.Visualization;

namespace HilTorqueLimiter.ConsoleApp;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            CommandLineOptions options = CommandLineOptions.Parse(args);
            if (options.Help)
            {
                WriteHelp();
                return 0;
            }

            using CancellationTokenSource cancellation = new();
            System.Console.CancelKeyPress += (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                cancellation.Cancel();
            };

            UdpTelemetrySource? sourceDisposable = null;
            ITelemetrySource source;
            if (options.Source == "udp")
            {
                if (!IPAddress.TryParse(options.ListenAddress, out IPAddress? address))
                {
                    throw new ArgumentException("--listen-address must be an IP address.");
                }

                UdpTelemetrySource udpSource = new(address, options.ListenPort);
                source = udpSource;
                sourceDisposable = udpSource;
            }
            else
            {
                source = new MockTelemetrySource(
                    options.Scenario,
                    options.Samples,
                    TimeSpan.FromMilliseconds(options.PeriodMilliseconds),
                    options.EffectiveRealTime);
            }

            try
            {
                return await RunAsync(source, options, cancellation.Token).ConfigureAwait(false);
            }
            finally
            {
                sourceDisposable?.Dispose();
            }
        }
        catch (OperationCanceledException)
        {
            System.Console.WriteLine("Simulation cancelled.");
            return 2;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            System.Console.Error.WriteLine($"Configuration error: {exception.Message}");
            System.Console.Error.WriteLine("Use --help for usage.");
            return 1;
        }
    }

    private static async Task<int> RunAsync(
        ITelemetrySource source,
        CommandLineOptions options,
        CancellationToken cancellationToken)
    {
        LimiterConfig config = new()
        {
            EnterSlipRatio = options.EnterSlip,
            ExitSlipRatio = options.ExitSlip,
        };
        TorqueLimiter limiter = new(config);

        ICanSink localSink = options.Animate ? new NullCanSink() : new TextCanSink();
        await using ICanSink sink = options.Gateway is null
            ? localSink
            : new CompositeCanSink(localSink, new UdpCanGatewaySink(options.Gateway));

        AsciiAnimationRenderer? renderer = options.Animate ? new AsciiAnimationRenderer(config) : null;
        AsciiAnimationView? view = options.Animate ? AsciiAnimationView.ForConsole() : null;
        int samples = 0;
        int limitedSamples = 0;
        int faultSamples = 0;
        double minimumTorque = 100.0;

        if (view is null)
        {
            ConsoleDashboard.WriteHeader();
        }
        else
        {
            view.Begin();
        }

        try
        {
            await foreach (TelemetrySample sample in source.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                TorqueLimitCommand command = limiter.Evaluate(sample, DateTimeOffset.UtcNow);
                CanFrame wheelFrame = CanProtocol.EncodeWheelSpeeds(sample);
                CanFrame torqueFrame = CanProtocol.EncodeTorqueLimit(command);

                if (view is not null && renderer is not null)
                {
                    view.Draw(renderer.Render(sample, command, [wheelFrame, torqueFrame]));
                }
                else
                {
                    ConsoleDashboard.WriteSample(sample, command);
                }

                await sink.SendAsync(wheelFrame, cancellationToken).ConfigureAwait(false);
                await sink.SendAsync(torqueFrame, cancellationToken).ConfigureAwait(false);

                samples++;
                limitedSamples += command.State is LimiterState.Limiting or LimiterState.Releasing ? 1 : 0;
                faultSamples += command.State == LimiterState.Fault ? 1 : 0;
                minimumTorque = Math.Min(minimumTorque, command.TorqueLimitPercent);
            }
        }
        finally
        {
            view?.End();
        }

        System.Console.WriteLine(new string('-', options.Animate ? AsciiAnimationRenderer.Width : 112));
        System.Console.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            "Summary: samples={0}, limited/releasing={1}, fault={2}, minimum simulated torque={3:F1}%",
            samples,
            limitedSamples,
            faultSamples,
            minimumTorque));
        return 0;
    }

    private static void WriteHelp()
    {
        System.Console.WriteLine(
            """
            CAN / HIL Torque Limiter demonstrator (.NET 10)

            Usage:
              dotnet run --project src/HilTorqueLimiter.Console -- [options]

            Options:
              --source mock|udp            Telemetry input (default: mock)
              --scenario dry|low-grip|fault|full
              --samples N                  Mock sample count (default: 170)
              --period-ms N                Mock period in ms (default: 50)
              --realtime true|false        Delay mock samples in wall-clock time
                                           (default: false; true with --view animation)
              --view table|animation       Text table with CAN frames, or ASCII animation
              --animate                    Shorthand for --view animation
              --listen-address IP          UDP bind address (default: 127.0.0.1)
              --listen-port PORT           Canonical JSON telemetry port (default: 15001)
              --gateway HOST:PORT          Also emit fixed 20-byte UDP/CAN envelopes
              --enter-slip RATIO           Intervention threshold (default: 0.12)
              --exit-slip RATIO            Release threshold (default: 0.08)
              --help                       Show this help

            Examples:
              dotnet run --project src/HilTorqueLimiter.Console -- \
                --scenario full --samples 170 --realtime false
              dotnet run --project src/HilTorqueLimiter.Console -- --animate

            This software is a textual HIL demonstrator, not a vehicle controller.
            """);
    }
}
