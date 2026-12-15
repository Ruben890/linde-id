using Commons.Contracts.Connector.V1;
using Documents.Infrastructure.Transport.Enums;
namespace Documents.Infrastructure.Transport.DTOs;

public sealed record DocumentObservationReceipt(Guid EventId, DocumentObservationReceiptStatus Status, DocumentVerificationStatus Verification = DocumentVerificationStatus.NotEvaluated);
