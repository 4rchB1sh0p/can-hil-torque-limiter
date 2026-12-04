using System.Buffers.Binary;

namespace HilTorqueLimiter.Core.Can;

/// <summary>Fixed 20-byte, versioned UDP transport from the PC HIL host to an ESP32 gateway.</summary>
public static class UdpCanEnvelope
{
    public const int Length = 20;

    public static byte[] Encode(CanFrame frame)
    {
        byte[] packet = new byte[Length];
        packet[0] = (byte)'H';
        packet[1] = (byte)'I';
        packet[2] = (byte)'L';
        packet[3] = (byte)'1';
        packet[4] = 1; // protocol version
        packet[5] = 0; // standard-ID flags
        BinaryPrimitives.WriteUInt32BigEndian(packet.AsSpan(6, 4), frame.Identifier);
        packet[10] = (byte)frame.Data.Length;
        frame.Data.CopyTo(packet, 11);
        packet[19] = Crc8J1850.Compute(packet.AsSpan(0, 19));
        return packet;
    }

    public static bool TryDecode(ReadOnlySpan<byte> packet, out CanFrame? frame)
    {
        frame = null;
        if (packet.Length != Length || packet[0] != 'H' || packet[1] != 'I' ||
            packet[2] != 'L' || packet[3] != '1' || packet[4] != 1 || packet[5] != 0 ||
            packet[10] > 8 || Crc8J1850.Compute(packet[..19]) != packet[19])
        {
            return false;
        }

        uint identifier = BinaryPrimitives.ReadUInt32BigEndian(packet.Slice(6, 4));
        if (identifier > 0x7FF)
        {
            return false;
        }

        frame = new CanFrame(identifier, packet.Slice(11, packet[10]));
        return true;
    }
}
