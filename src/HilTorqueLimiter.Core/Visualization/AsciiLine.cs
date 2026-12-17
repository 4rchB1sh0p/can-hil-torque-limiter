namespace HilTorqueLimiter.Core.Visualization;

/// <summary>Text span with a semantic tone.</summary>
public readonly record struct AsciiSpan(string Text, AsciiTone Tone);

/// <summary>One line of an ASCII frame, built from toned spans. Adjacent spans with the same tone are merged.</summary>
public sealed class AsciiLine
{
    private readonly List<AsciiSpan> _spans = [];

    public IReadOnlyList<AsciiSpan> Spans => _spans;

    public int Length { get; private set; }

    public AsciiLine Add(string text, AsciiTone tone = AsciiTone.Default)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return this;
        }

        if (_spans.Count > 0 && _spans[^1].Tone == tone)
        {
            _spans[^1] = _spans[^1] with { Text = _spans[^1].Text + text };
        }
        else
        {
            _spans.Add(new AsciiSpan(text, tone));
        }

        Length += text.Length;
        return this;
    }

    public AsciiLine Add(char character, AsciiTone tone = AsciiTone.Default) => Add(character.ToString(), tone);

    public override string ToString() => string.Concat(_spans.Select(span => span.Text));
}
