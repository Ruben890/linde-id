using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Processing;
internal interface IProviderBinding
{
    ConnectorCapability Capability { get; }

    Task<ValidationResult> QueryAsync(ValidationJob job, CancellationToken ct);
}
