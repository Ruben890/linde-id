namespace Verification.Infrastructure.Messaging.DTOs;

public sealed record DeliveryLease(Guid Id, Guid LeaseId, int Attempts);
