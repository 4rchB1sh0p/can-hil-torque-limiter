using System.Text;
using HilTorqueLimiter.Core.Visualization;

namespace HilTorqueLimiter.ConsoleApp;

/// <summary>
/// Draws ASCII frames in place on an ANSI/VT terminal. The cursor is hidden while the animation
/// runs and restored on <see cref="End"/>. When output is redirected, only the last frame is written,
/// without escape sequences, so logs stay readable.
/// </summary>
internal sealed class AsciiAnimationView
{
    private const string Escape = "\u001b[";

    private readonly TextWriter _output;
    private readonly bool _interactive;
    private readonly bool _color;
    private IReadOnlyList<AsciiLine>? _lastFrame;
    private bool _started;

    public AsciiAnimationView(TextWriter output, bool interactive, bool color)
    {
        _output = output;
        _interactive = interactive;
        _color = interactive && color;
    }

    public static AsciiAnimationView ForConsole()
    {
        bool interactive = !System.Console.IsOutputRedirected;
        bool color = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
        return new AsciiAnimationView(System.Console.Out, interactive, color);
    }

    public void Begin()
    {
        _started = true;
        if (_interactive)
        {
            _output.Write($"{Escape}?25l{Escape}2J{Escape}H");
            _output.Flush();
        }
    }

    public void Draw(IReadOnlyList<AsciiLine> frame)
    {
        _lastFrame = frame;
        if (!_interactive)
        {
            return;
        }

        StringBuilder buffer = new(8192);
        buffer.Append(Escape).Append('H');
        AppendFrame(buffer, frame, ansi: true);
        buffer.Append(Escape).Append('J');
        _output.Write(buffer.ToString());
        _output.Flush();
    }

    public void End()
    {
        if (!_started)
        {
            return;
        }

        _started = false;
        if (_interactive)
        {
            _output.Write($"{Escape}0m{Escape}?25h");
        }
        else if (_lastFrame is not null)
        {
            StringBuilder buffer = new(8192);
            AppendFrame(buffer, _lastFrame, ansi: false);
            _output.Write(buffer.ToString());
        }

        _output.Flush();
    }

    private void AppendFrame(StringBuilder buffer, IReadOnlyList<AsciiLine> frame, bool ansi)
    {
        foreach (AsciiLine line in frame)
        {
            foreach (AsciiSpan span in line.Spans)
            {
                if (_color && ansi && span.Tone != AsciiTone.Default)
                {
                    buffer.Append(Escape).Append(ToSgr(span.Tone)).Append('m').Append(span.Text).Append(Escape).Append("0m");
                }
                else
                {
                    buffer.Append(span.Text);
                }
            }

            if (ansi)
            {
                buffer.Append(Escape).Append('K');
            }

            buffer.Append('\n');
        }
    }

    private static string ToSgr(AsciiTone tone) => tone switch
    {
        AsciiTone.Dim => "90",
        AsciiTone.Title => "1;97",
        AsciiTone.Good => "32",
        AsciiTone.Warn => "1;33",
        AsciiTone.Info => "36",
        AsciiTone.Bad => "1;31",
        _ => "0",
    };
}
