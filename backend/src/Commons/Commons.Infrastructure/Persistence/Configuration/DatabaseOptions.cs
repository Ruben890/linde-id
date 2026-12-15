namespace Commons.Infrastructure.Persistence.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public int ConnectionTimeoutSeconds { get; set; } = 5;
    public int CommandTimeoutSeconds { get; set; } = 10;
    public int MaximumPoolSize { get; set; } = 20;
}
