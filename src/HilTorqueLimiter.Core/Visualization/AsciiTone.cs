namespace HilTorqueLimiter.Core.Visualization;

/// <summary>Semantic colour of a text span. The console maps tones to ANSI colours; plain output ignores them.</summary>
public enum AsciiTone
{
    Default = 0,
    Dim,
    Title,
    Good,
    Warn,
    Info,
    Bad,
}
