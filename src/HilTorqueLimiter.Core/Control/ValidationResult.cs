namespace HilTorqueLimiter.Core.Control;

public readonly record struct ValidationResult(bool IsValid, string Reason)
{
    public static ValidationResult Valid() => new(true, "Input valid");

    public static ValidationResult Invalid(string reason) => new(false, reason);
}
