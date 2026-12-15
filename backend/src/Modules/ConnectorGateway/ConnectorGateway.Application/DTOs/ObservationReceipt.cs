using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.Enums;

namespace ConnectorGateway.Application.DTOs;

public sealed record ObservationReceipt(Guid EventId, ObservationDispatchStatus Status, DocumentVerificationStatus Verification = DocumentVerificationStatus.NotEvaluated);
