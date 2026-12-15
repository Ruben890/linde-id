namespace Verification.Domain.ValueObjects;

public sealed record VerificationId
{
    public Guid Value { get; }

    public VerificationId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Identifier must not be empty.", nameof(value));
        }

        Value = value;
    }
}
