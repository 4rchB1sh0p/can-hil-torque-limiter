using System.Globalization;
using System.Text;
using HilTorqueLimiter.Core.Can;
using HilTorqueLimiter.Core.Control;
using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Visualization;

/// <summary>
/// Builds one ASCII frame per limiter evaluation: a side-view car with spinning wheels and
/// wheel-spin smoke on a scrolling road, wheel-speed, slip and torque gauges, the state machine,
/// a torque history chart and the transmitted CAN frames. Rendering is pure and deterministic;
/// the caller decides how frames reach the screen.
/// </summary>
public sealed class AsciiAnimationRenderer
{
    public const int Width = 80;
    public const int HistoryLength = 60;

    private const int ChartRows = 5;
    private const int CarLeft = 22;
    private const int MaximumSmokeLength = 18;
    private const int WheelGaugeWidth = 40;
    private const double WheelGaugeMaximumMps = 40.0;
    private const int SlipGaugeWidth = 30;
    private const double SlipGaugeMaximum = 0.30;
    private const int TorqueGaugeWidth = 40;
    private const double WheelPhasePerMps = 0.025;
    private const double RoadCharsPerMps = 0.05;
    private const string Spokes = "|/-\\";
    private const string SmokeGlyphs = "~:.'~ .:";
    private const string RoadPattern = "===_________";

    private static readonly string[] CarRows =
    [
        "         ________________          ",
        " _______/   |        |   \\________ ",
        " |   HIL RIG       [TL-ECU]      |>",
        " '--( R )---------------( F )---'  ",
    ];

    private static readonly LimiterState[] States =
        [LimiterState.Normal, LimiterState.Limiting, LimiterState.Releasing, LimiterState.Fault];

    private readonly LimiterConfig _config;
    private readonly Queue<(double TorquePercent, LimiterState State)> _history = new();
    private double _frontPhase;
    private double _rearPhase;
    private double _roadOffset;
    private long _frameIndex;

    public AsciiAnimationRenderer(LimiterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _config = config;
    }

    /// <summary>Number of lines in every frame.</summary>
    public static int FrameHeight => 33;

    public IReadOnlyList<AsciiLine> Render(
        TelemetrySample sample,
        TorqueLimitCommand command,
        IReadOnlyList<CanFrame> transmittedFrames)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(transmittedFrames);

        Advance(sample, command);
        List<AsciiLine> lines = [];
        AddTitle(lines, sample);
        AddStatus(lines, command);
        lines.Add(new AsciiLine());
        AddScene(lines, sample, command);
        lines.Add(new AsciiLine());
        AddWheelGauges(lines, sample);
        lines.Add(new AsciiLine());
        AddSlipGauge(lines, command);
        AddTorqueGauge(lines, command);
        AddStateMachine(lines, command);
        lines.Add(new AsciiLine());
        AddHistoryChart(lines);
        lines.Add(new AsciiLine());
        AddCanFrames(lines, transmittedFrames);
        lines.Add(new AsciiLine().Add("  Simulation only. Not vehicle software. Ctrl+C to stop.", AsciiTone.Dim));
        return lines;
    }

    private void Advance(TelemetrySample sample, TorqueLimitCommand command)
    {
        _frameIndex++;
        WheelSpeeds wheels = sample.WheelSpeedsMps;
        _frontPhase += (wheels.FrontLeft + wheels.FrontRight) / 2.0 * WheelPhasePerMps;
        _rearPhase += wheels.MaximumDrivenRear * WheelPhasePerMps;
        _roadOffset += Math.Max(0.0, sample.VehicleSpeedMps) * RoadCharsPerMps;

        _history.Enqueue((command.TorqueLimitPercent, command.State));
        while (_history.Count > HistoryLength)
        {
            _ = _history.Dequeue();
        }
    }

    private static void AddTitle(List<AsciiLine> lines, TelemetrySample sample)
    {
        const string title = " CAN / HIL TORQUE LIMITER :: ASCII LIVE VIEW";
        string right = Format("seq {0,5}   v {1,5:F1} m/s ", sample.Sequence, sample.VehicleSpeedMps);
        lines.Add(new AsciiLine()
            .Add(title, AsciiTone.Title)
            .Add(new string(' ', Math.Max(1, Width - title.Length - right.Length)))
            .Add(right, AsciiTone.Dim));
        lines.Add(new AsciiLine().Add(new string('=', Width), AsciiTone.Dim));
    }

    private void AddStatus(List<AsciiLine> lines, TorqueLimitCommand command)
    {
        AsciiLine line = new();
        switch (command.State)
        {
            case LimiterState.Fault:
                bool blinkOn = _frameIndex % 4 < 2;
                line.Add(
                    Format("  !! FAULT: {0} -> torque cut to {1:F0} % !!", command.Reason, command.TorqueLimitPercent),
                    blinkOn ? AsciiTone.Bad : AsciiTone.Warn);
                break;
            case LimiterState.Limiting:
                line.Add(Format("  >> TRACTION LIMIT ACTIVE: {0}", command.Reason), AsciiTone.Warn);
                break;
            case LimiterState.Releasing:
                line.Add(Format("  << RELEASING: {0}", command.Reason), AsciiTone.Info);
                break;
            default:
                line.Add(Format("  OK  {0}", command.Reason), AsciiTone.Good);
                break;
        }

        lines.Add(line);
    }

    private void AddScene(List<AsciiLine> lines, TelemetrySample sample, TorqueLimitCommand command)
    {
        char rearSpoke = Spokes[PositiveModulo((int)Math.Floor(_rearPhase), Spokes.Length)];
        char frontSpoke = Spokes[PositiveModulo((int)Math.Floor(_frontPhase), Spokes.Length)];
        double smokeIntensity = Math.Clamp((command.RawSlipRatio - _config.ExitSlipRatio) / 0.20, 0.0, 1.0);
        int smokeLength = (int)Math.Round(smokeIntensity * MaximumSmokeLength, MidpointRounding.AwayFromZero);
        AsciiTone carTone = command.State switch
        {
            LimiterState.Fault => AsciiTone.Bad,
            LimiterState.Limiting => AsciiTone.Warn,
            LimiterState.Releasing => AsciiTone.Info,
            _ => AsciiTone.Default,
        };

        for (int row = 0; row < CarRows.Length; row++)
        {
            AsciiLine line = new();
            int smokeForRow = row switch
            {
                2 => smokeLength * 2 / 3,
                3 => smokeLength,
                _ => 0,
            };

            line.Add(new string(' ', CarLeft - smokeForRow));
            if (smokeForRow > 0)
            {
                StringBuilder smoke = new(smokeForRow);
                for (int column = 0; column < smokeForRow; column++)
                {
                    smoke.Append(SmokeGlyphs[PositiveModulo(column + (int)(_frameIndex % SmokeGlyphs.Length) + row, SmokeGlyphs.Length)]);
                }

                line.Add(smoke.ToString(), AsciiTone.Dim);
            }

            string car = CarRows[row];
            int rear = car.IndexOf('R', StringComparison.Ordinal);
            int front = car.IndexOf('F', StringComparison.Ordinal);
            if (row == CarRows.Length - 1 && rear >= 0 && front > rear)
            {
                AsciiTone rearTone = command.RawSlipRatio > _config.EnterSlipRatio ? AsciiTone.Warn : carTone;
                line.Add(car[..rear], carTone)
                    .Add(rearSpoke, rearTone)
                    .Add(car[(rear + 1)..front], carTone)
                    .Add(frontSpoke, carTone)
                    .Add(car[(front + 1)..], carTone);
            }
            else
            {
                line.Add(car, carTone);
            }

            lines.Add(line);
        }

        StringBuilder road = new(Width);
        int offset = (int)Math.Floor(_roadOffset);
        for (int column = 0; column < Width; column++)
        {
            road.Append(RoadPattern[PositiveModulo(column + offset, RoadPattern.Length)]);
        }

        lines.Add(new AsciiLine().Add(road.ToString(), AsciiTone.Dim));
        lines.Add(new AsciiLine().Add(
            Format("  road {0,5:F1} m/s    driven-wheel tread {1,5:F1} m/s    raw slip {2,6:P1}",
                sample.VehicleSpeedMps,
                sample.WheelSpeedsMps.MaximumDrivenRear,
                command.RawSlipRatio),
            AsciiTone.Dim));
    }

    private void AddWheelGauges(List<AsciiLine> lines, TelemetrySample sample)
    {
        lines.Add(new AsciiLine()
            .Add("  WHEEL SPEED  m/s   ", AsciiTone.Title)
            .Add("0         10        20        30        40", AsciiTone.Dim));

        WheelSpeeds wheels = sample.WheelSpeedsMps;
        AddWheelGauge(lines, "FL", wheels.FrontLeft, sample.VehicleSpeedMps, driven: false);
        AddWheelGauge(lines, "FR", wheels.FrontRight, sample.VehicleSpeedMps, driven: false);
        AddWheelGauge(lines, "RL", wheels.RearLeft, sample.VehicleSpeedMps, driven: true);
        AddWheelGauge(lines, "RR", wheels.RearRight, sample.VehicleSpeedMps, driven: true);
    }

    private void AddWheelGauge(List<AsciiLine> lines, string name, double wheelSpeed, double vehicleSpeed, bool driven)
    {
        int total = ToColumns(wheelSpeed, WheelGaugeMaximumMps, WheelGaugeWidth);
        int grip = Math.Min(total, ToColumns(vehicleSpeed, WheelGaugeMaximumMps, WheelGaugeWidth));
        double slip = (wheelSpeed - vehicleSpeed) / Math.Max(Math.Abs(vehicleSpeed), _config.SlipDenominatorFloorMps);
        AsciiTone excessTone = slip > _config.EnterSlipRatio ? AsciiTone.Warn : AsciiTone.Info;

        AsciiLine line = new AsciiLine()
            .Add(Format("   {0} {1,5:F1}  ", name, wheelSpeed))
            .Add(new string(' ', 7))
            .Add('[', AsciiTone.Dim)
            .Add(new string('=', grip), driven ? AsciiTone.Good : AsciiTone.Info)
            .Add(new string('#', total - grip), excessTone)
            .Add(new string(' ', WheelGaugeWidth - total))
            .Add(']', AsciiTone.Dim);
        if (driven)
        {
            line.Add(Format(" slip {0,6:P1}", slip), excessTone);
        }

        lines.Add(line);
    }

    private void AddSlipGauge(List<AsciiLine> lines, TorqueLimitCommand command)
    {
        int filled = ToColumns(command.FilteredSlipRatio, SlipGaugeMaximum, SlipGaugeWidth);
        int exitColumn = ToColumns(_config.ExitSlipRatio, SlipGaugeMaximum, SlipGaugeWidth);
        int enterColumn = ToColumns(_config.EnterSlipRatio, SlipGaugeMaximum, SlipGaugeWidth);
        AsciiTone tone = command.FilteredSlipRatio >= _config.EnterSlipRatio
            ? AsciiTone.Warn
            : command.FilteredSlipRatio >= _config.ExitSlipRatio ? AsciiTone.Info : AsciiTone.Good;

        AsciiLine gauge = new AsciiLine()
            .Add("  SLIP (filtered) ", AsciiTone.Title)
            .Add(Format("{0,6:P1}  ", command.FilteredSlipRatio))
            .Add('[', AsciiTone.Dim);
        for (int column = 0; column < SlipGaugeWidth; column++)
        {
            if (column < filled)
            {
                gauge.Add('#', tone);
            }
            else if (column == exitColumn || column == enterColumn)
            {
                gauge.Add(':', AsciiTone.Dim);
            }
            else
            {
                gauge.Add('.', AsciiTone.Dim);
            }
        }

        gauge.Add(']', AsciiTone.Dim).Add("  0..30 %", AsciiTone.Dim);
        lines.Add(gauge);

        int prefix = "  SLIP (filtered) ".Length + "00.0 %  [".Length;
        char[] markers = new string(' ', SlipGaugeWidth + 20).ToCharArray();
        markers[exitColumn] = '^';
        markers[enterColumn] = '^';
        string exitLabel = Format("exit {0:0.#}%", _config.ExitSlipRatio * 100.0);
        string enterLabel = Format("enter {0:0.#}%", _config.EnterSlipRatio * 100.0);
        int exitLabelStart = Math.Max(0, exitColumn - exitLabel.Length - 1);
        exitLabel.CopyTo(0, markers, exitLabelStart, exitLabel.Length);
        enterLabel.CopyTo(0, markers, enterColumn + 2, enterLabel.Length);
        lines.Add(new AsciiLine().Add(new string(' ', prefix)).Add(new string(markers).TrimEnd(), AsciiTone.Dim));
    }

    private static void AddTorqueGauge(List<AsciiLine> lines, TorqueLimitCommand command)
    {
        int filled = ToColumns(command.TorqueLimitPercent, 100.0, TorqueGaugeWidth);
        lines.Add(new AsciiLine()
            .Add("  TORQUE LIMIT    ", AsciiTone.Title)
            .Add(Format("{0,5:F1} %  ", command.TorqueLimitPercent))
            .Add('[', AsciiTone.Dim)
            .Add(new string('#', filled), StateTone(command.State))
            .Add(new string('.', TorqueGaugeWidth - filled), AsciiTone.Dim)
            .Add(']', AsciiTone.Dim)
            .Add(Format(" -{0,4:F1} %", command.ReductionPercent), AsciiTone.Dim));
    }

    private static void AddStateMachine(List<AsciiLine> lines, TorqueLimitCommand command)
    {
        AsciiLine line = new AsciiLine().Add("  STATE           ", AsciiTone.Title);
        foreach (LimiterState state in States)
        {
            string name = state.ToString().ToUpperInvariant();
            if (state == command.State)
            {
                line.Add(Format("[> {0} <]", name), StateTone(state));
            }
            else
            {
                line.Add(Format("   {0}   ", name.ToLowerInvariant()), AsciiTone.Dim);
            }

            line.Add(" ");
        }

        lines.Add(line);
    }

    private void AddHistoryChart(List<AsciiLine> lines)
    {
        lines.Add(new AsciiLine()
            .Add("  TORQUE HISTORY  ", AsciiTone.Title)
            .Add(Format("last {0} samples", HistoryLength), AsciiTone.Dim));

        (double TorquePercent, LimiterState State)[] history = [.. _history];
        for (int row = 0; row < ChartRows; row++)
        {
            double threshold = ChartRows - row;
            string axis = row switch
            {
                0 => " 100 % |",
                ChartRows - 1 => "   0 % |",
                _ => "       |",
            };

            AsciiLine line = new AsciiLine().Add("    ").Add(axis, AsciiTone.Dim);
            line.Add(new string(' ', HistoryLength - history.Length));
            foreach ((double torque, LimiterState state) in history)
            {
                double level = torque / 100.0 * ChartRows;
                if (level >= threshold - 0.25)
                {
                    line.Add('#', StateTone(state));
                }
                else if (level >= threshold - 0.75)
                {
                    line.Add('.', StateTone(state));
                }
                else if (state == LimiterState.Fault && row == ChartRows - 1)
                {
                    line.Add('x', AsciiTone.Bad);
                }
                else
                {
                    line.Add(' ');
                }
            }

            lines.Add(line);
        }

        lines.Add(new AsciiLine().Add("           +" + new string('-', HistoryLength) + "> t", AsciiTone.Dim));
    }

    private static void AddCanFrames(List<AsciiLine> lines, IReadOnlyList<CanFrame> frames)
    {
        for (int index = 0; index < 2; index++)
        {
            AsciiLine line = new AsciiLine().Add("  CAN TX  ", AsciiTone.Title);
            if (index < frames.Count)
            {
                CanFrame frame = frames[index];
                string label = frame.Identifier switch
                {
                    CanProtocol.WheelSpeedsId => "wheel speeds",
                    CanProtocol.TorqueLimitCommandId => "torque limit",
                    _ => "frame",
                };
                line.Add(Format("0x{0:X3} {1,-13}", frame.Identifier, label))
                    .Add(Format("[{0}] ", frame.Data.Length), AsciiTone.Dim)
                    .Add(string.Join(' ', frame.Data.Select(value => value.ToString("X2", CultureInfo.InvariantCulture))), AsciiTone.Info);
            }

            lines.Add(line);
        }
    }

    private static AsciiTone StateTone(LimiterState state) => state switch
    {
        LimiterState.Limiting => AsciiTone.Warn,
        LimiterState.Releasing => AsciiTone.Info,
        LimiterState.Fault => AsciiTone.Bad,
        _ => AsciiTone.Good,
    };

    private static int ToColumns(double value, double maximum, int width)
    {
        double ratio = double.IsFinite(value) ? Math.Clamp(value / maximum, 0.0, 1.0) : 0.0;
        return (int)Math.Round(ratio * width, MidpointRounding.AwayFromZero);
    }

    private static int PositiveModulo(int value, int modulus) => ((value % modulus) + modulus) % modulus;

    private static string Format(string format, params object[] arguments) =>
        string.Format(CultureInfo.InvariantCulture, format, arguments);
}
