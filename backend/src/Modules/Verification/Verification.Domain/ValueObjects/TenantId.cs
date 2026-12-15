namespace Verification.Domain.ValueObjects;

public sealed record TenantId
{
    public Guid Value { get; }

    public TenantId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Identifier must not be empty.", nameof(value));
        }

        Value = value;
    }
}
