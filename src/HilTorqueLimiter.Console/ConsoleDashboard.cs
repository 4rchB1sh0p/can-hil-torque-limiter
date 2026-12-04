using System.Globalization;
using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.ConsoleApp;

internal static class ConsoleDashboard
{
    public static void WriteHeader()
    {
        System.Console.WriteLine("CAN / HIL TORQUE LIMITER — SIMULATION ONLY");
        System.Console.WriteLine(" seq | speed | wheel speeds FL/FR/RL/RR (m/s) | raw/filt slip | state      | torque");
        System.Console.WriteLine(new string('-', 112));
    }

    public static void WriteSample(TelemetrySample sample, TorqueLimitCommand command)
    {
        string line = string.Format(
            CultureInfo.InvariantCulture,
            "{0,4} | {1,5:F1} | {2,5:F1}/{3,5:F1}/{4,5:F1}/{5,5:F1}       | {6,6:P1}/{7,6:P1} | {8,-10} | {9,5:F1}%  {10}",
            sample.Sequence,
            sample.VehicleSpeedMps,
            sample.WheelSpeedsMps.FrontLeft,
            sample.WheelSpeedsMps.FrontRight,
            sample.WheelSpeedsMps.RearLeft,
            sample.WheelSpeedsMps.RearRight,
            command.RawSlipRatio,
            command.FilteredSlipRatio,
            command.State,
            command.TorqueLimitPercent,
            command.Reason);
        System.Console.WriteLine(line);
    }
}
