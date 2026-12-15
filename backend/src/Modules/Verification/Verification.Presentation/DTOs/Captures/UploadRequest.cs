using System.Text.Json.Serialization;
using Verification.Domain.Enums.Captures;
namespace Verification.Presentation.DTOs.Captures;

public sealed record UploadRequest([property: JsonRequired] CaptureSide Side, [property: JsonRequired] long Length,
    [property: JsonRequired] string Sha256, [property: JsonRequired] string ContentType);
