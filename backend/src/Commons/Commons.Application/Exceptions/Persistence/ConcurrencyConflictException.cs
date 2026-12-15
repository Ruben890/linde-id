namespace Commons.Application.Exceptions.Persistence;

public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException() : base("A concurrent operation changed the resource.") { }
}
