namespace Company.Domain.ValueObjects;

public sealed record SessionLifetime
{
    public int Minutes { get; }

    public SessionLifetime(int minutes)
    {
        if (minutes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(minutes), "Session lifetime must be positive.");
        }

        Minutes = minutes;
    }
}
