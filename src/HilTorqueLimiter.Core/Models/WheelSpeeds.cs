namespace HilTorqueLimiter.Core.Models;

/// <summary>Linear wheel-tread speeds in metres per second, ordered FL, FR, RL, RR.</summary>
public readonly record struct WheelSpeeds(
    double FrontLeft,
    double FrontRight,
    double RearLeft,
    double RearRight)
{
    public IEnumerable<double> All
    {
        get
        {
            yield return FrontLeft;
            yield return FrontRight;
            yield return RearLeft;
            yield return RearRight;
        }
    }

    public double MaximumDrivenRear => Math.Max(RearLeft, RearRight);
}
