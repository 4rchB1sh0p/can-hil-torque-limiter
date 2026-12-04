namespace HilTorqueLimiter.Core.Can;

/// <summary>CRC-8/SAE-J1850: polynomial 0x1D, init 0xFF, xor-out 0xFF.</summary>
public static class Crc8J1850
{
    public static byte Compute(ReadOnlySpan<byte> data)
    {
        byte crc = 0xFF;
        foreach (byte value in data)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (byte)((crc & 0x80) != 0 ? (crc << 1) ^ 0x1D : crc << 1);
            }
        }

        return (byte)(crc ^ 0xFF);
    }
}
