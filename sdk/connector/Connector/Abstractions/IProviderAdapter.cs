using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Abstractions;

/// <summary>ACL de consulta al proveedor de la empresa; devuelve su DTO TResponse.</summary>
public interface IProviderAdapter<TResponse>
{
    /// <summary>Recibe la consulta tipada y CancellationToken; devuelve la respuesta o atestación sin registrarla.</summary>
    Task<TResponse> QueryAsync(IdentityQuery identity, CancellationToken cancellationToken);
}
