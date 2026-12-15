using Commons.Contracts.Connector.V1;

namespace ConnectorGateway.Infrastructure.Delivery.Models;

internal sealed class PendingObservation(DocumentScanned document)
{
    public DocumentScanned Document { get; } = document;
    public TaskCompletionSource<DocumentVerificationStatus> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
