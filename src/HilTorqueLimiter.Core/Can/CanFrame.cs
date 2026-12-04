namespace HilTorqueLimiter.Core.Can;

/// <summary>Classical CAN 2.0 frame. This demonstrator uses only 11-bit identifiers.</summary>
public sealed record CanFrame
{
    public CanFrame(uint identifier, ReadOnlySpan<byte> data)
    {
        if (identifier > 0x7FF)
        {
            throw new ArgumentOutOfRangeException(nameof(identifier), "Only 11-bit identifiers are supported.");
        }

        if (data.Length > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(data), "Classical CAN payload is limited to eight bytes.");
        }

        Identifier = identifier;
        Data = data.ToArray();
    }

    public uint Identifier { get; }

    public byte[] Data { get; }

    public string ToHexString() => Convert.ToHexString(Data);
}
