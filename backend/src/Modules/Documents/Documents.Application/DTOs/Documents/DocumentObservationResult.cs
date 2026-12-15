using Documents.Domain.Enums;

namespace Documents.Application.DTOs.Documents;

public sealed record DocumentObservationResult(DocumentDeliveryStatus Delivery, DocumentValidationOutcome Outcome);
