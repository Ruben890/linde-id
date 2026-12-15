using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Commons.Infrastructure.Persistence.Configuration;

public static class DatabaseConnection
{
    public static string Read(IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Identity");
        var options = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new();
        if (string.IsNullOrWhiteSpace(connection) || options.ConnectionTimeoutSeconds is < 1 or > 120 ||
            options.CommandTimeoutSeconds is < 1 or > 300 || options.MaximumPoolSize is < 1 or > 1000)
        {
            throw new InvalidOperationException("Invalid database connection configuration.");
        }

        return new NpgsqlConnectionStringBuilder(connection)
        {
            Timeout = options.ConnectionTimeoutSeconds,
            CommandTimeout = options.CommandTimeoutSeconds,
            MaxPoolSize = options.MaximumPoolSize,
            IncludeErrorDetail = false,
            LogParameters = false
        }.ConnectionString;
    }
}
