using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Abstractions;

/// <summary>Convierte la respuesta TResponse del proveedor al contrato normalizado.</summary>
public interface IResultMapper<TResponse>
{
    /// <summary>Convierte el DTO recibido al contrato tipado de destino, manteniendo datos ausentes como desconocidos.</summary>
    ValidationResult Map(TResponse response);
}
