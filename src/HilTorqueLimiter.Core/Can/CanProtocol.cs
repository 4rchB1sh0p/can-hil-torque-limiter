using System.Buffers.Binary;
using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.Core.Can;

public static class CanProtocol
{
    public const uint WheelSpeedsId = 0x180;
    public const uint TorqueLimitCommandId = 0x200;
    private const double WheelSpeedScale = 100.0; // 0.01 m/s per bit
    private const double PercentToPermille = 10.0;
    private const double SlipToMilliRatio = 1000.0;

    public static CanFrame EncodeWheelSpeeds(TelemetrySample sample)
    {
        Span<byte> data = stackalloc byte[8];
        WriteScaledUnsigned16(data[0..2], sample.WheelSpeedsMps.FrontLeft, WheelSpeedScale);
        WriteScaledUnsigned16(data[2..4], sample.WheelSpeedsMps.FrontRight, WheelSpeedScale);
        WriteScaledUnsigned16(data[4..6], sample.WheelSpeedsMps.RearLeft, WheelSpeedScale);
        WriteScaledUnsigned16(data[6..8], sample.WheelSpeedsMps.RearRight, WheelSpeedScale);
        return new CanFrame(WheelSpeedsId, data);
    }

    public static CanFrame EncodeTorqueLimit(TorqueLimitCommand command)
    {
        Span<byte> data = stackalloc byte[8];
        data[0] = (byte)(((byte)command.State << 4) | ((byte)command.Sequence & 0x0F));
        WriteScaledUnsigned16(data[1..3], command.TorqueLimitPercent, PercentToPermille);
        WriteScaledUnsigned16(data[3..5], command.ReductionPercent, PercentToPermille);

        int slipMilli = (int)Math.Round(command.FilteredSlipRatio * SlipToMilliRatio, MidpointRounding.AwayFromZero);
        BinaryPrimitives.WriteInt16LittleEndian(data[5..7], (short)Math.Clamp(slipMilli, short.MinValue, short.MaxValue));

        Span<byte> protectedData = stackalloc byte[9];
        protectedData[0] = (byte)(TorqueLimitCommandId >> 8);
        protectedData[1] = (byte)(TorqueLimitCommandId & 0xFF);
        data[..7].CopyTo(protectedData[2..]);
        data[7] = Crc8J1850.Compute(protectedData);
        return new CanFrame(TorqueLimitCommandId, data);
    }

    public static bool HasValidApplicationCrc(CanFrame frame)
    {
        if (frame.Identifier != TorqueLimitCommandId || frame.Data.Length != 8)
        {
            return false;
        }

        Span<byte> protectedData = stackalloc byte[9];
        protectedData[0] = (byte)(frame.Identifier >> 8);
        protectedData[1] = (byte)(frame.Identifier & 0xFF);
        frame.Data.AsSpan(0, 7).CopyTo(protectedData[2..]);
        return Crc8J1850.Compute(protectedData) == frame.Data[7];
    }

    private static void WriteScaledUnsigned16(Span<byte> destination, double value, double scale)
    {
        int raw = (int)Math.Round(value * scale, MidpointRounding.AwayFromZero);
        BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)Math.Clamp(raw, 0, ushort.MaxValue));
    }
}
