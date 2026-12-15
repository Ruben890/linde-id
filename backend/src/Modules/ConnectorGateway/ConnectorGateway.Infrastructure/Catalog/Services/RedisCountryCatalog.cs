using System.Text.Json;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Infrastructure.Catalog.Models;
using ConnectorGateway.Infrastructure.Catalog.Parsing;
using StackExchange.Redis;

namespace ConnectorGateway.Infrastructure.Catalog.Services;

public sealed class RedisCountryCatalog(IConnectionMultiplexer redis, IHttpClientFactory clients, TimeProvider clock, CountryCatalogOptions options) : ICountryCatalog
{
    public async Task<CountryResolution> ResolveAsync(IReadOnlyList<string> codes, CancellationToken ct)
    {
        if (codes.Count > 128)
        {
            throw new ArgumentException("Maximum 128 country codes.");
        }

        ct.ThrowIfCancellationRequested();
        var value = await redis.GetDatabase().StringGetAsync(options.CacheKey).WaitAsync(ct);
        if (value.IsNullOrEmpty)
        {
            return new(false, new Dictionary<string, string?>());
        }

        var snapshot = JsonSerializer.Deserialize<CountrySnapshot>(value.ToString())!;
        return new(true, codes.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(code => code, code => snapshot.Countries.GetValueOrDefault(code.ToUpperInvariant())));
    }

    public async Task RefreshAsync(CancellationToken ct)
    {
        var database = redis.GetDatabase();
        var token = Guid.NewGuid().ToString("N");
        if (!await database.LockTakeAsync(options.CacheKey + ":lock", token, TimeSpan.FromSeconds(options.LockSeconds)).WaitAsync(ct))
        {
            return;
        }

        try
        {
            var current = await database.StringGetAsync(options.CacheKey).WaitAsync(ct);
            if (!current.IsNullOrEmpty && JsonSerializer.Deserialize<CountrySnapshot>(current.ToString())!.RefreshedAt.AddDays(30) > clock.GetUtcNow())
            {
                return;
            }

            using var http = clients.CreateClient(nameof(RedisCountryCatalog));
            using var mappings = JsonDocument.Parse(await http.GetStringAsync(new Uri(new Uri(options.SourceRoot), "codeMappings.json"), ct));
            using var aliases = JsonDocument.Parse(await http.GetStringAsync(new Uri(new Uri(options.SourceRoot), "aliases.json"), ct));
            var countries = CldrCountryMappings.Read(mappings.RootElement, aliases.RootElement);
            await database.StringSetAsync(options.CacheKey, JsonSerializer.Serialize(new CountrySnapshot(clock.GetUtcNow(), countries))).WaitAsync(ct);
        }
        finally
        {
            await database.LockReleaseAsync(options.CacheKey + ":lock", token);
        }
    }
}
