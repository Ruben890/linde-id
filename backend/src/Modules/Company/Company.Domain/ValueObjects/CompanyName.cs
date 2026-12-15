namespace Company.Domain.ValueObjects;

public sealed record CompanyName
{
    public string Value { get; }

    public CompanyName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 150)
        {
            throw new ArgumentException("Company name is required and cannot exceed 150 characters.");
        }
        Value = value.Trim();
    }
}
