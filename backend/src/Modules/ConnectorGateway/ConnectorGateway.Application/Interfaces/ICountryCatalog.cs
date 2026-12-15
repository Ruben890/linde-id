using ConnectorGateway.Application.DTOs;

namespace ConnectorGateway.Application.Interfaces;
public interface ICountryCatalog
{
    Task<CountryResolution> ResolveAsync(IReadOnlyList<string> countries, CancellationToken ct);
    Task RefreshAsync(CancellationToken ct);
}
