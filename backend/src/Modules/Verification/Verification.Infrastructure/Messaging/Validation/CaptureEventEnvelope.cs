using System.Text.Json;
using Commons.Application.DTOs.Messaging;
using Verification.Application.DTOs.Events;

namespace Verification.Infrastructure.Messaging.Validation;

internal static class CaptureEventEnvelope
{
    public static void Validate(CaptureEvent message, EventPosition position)
    {
        if (message.EventType != position.Topic || position.Key != $"{message.TenantId:N}:{message.VerificationId:N}")
        {
            throw new JsonException();
        }
    }
}
