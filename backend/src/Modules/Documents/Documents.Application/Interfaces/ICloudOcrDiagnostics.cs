using Commons.Contracts.Documents.Enums;
using Documents.Application.DTOs.Documents;
using Documents.Domain.Enums;

namespace Documents.Application.Interfaces;

public interface ICloudOcrDiagnostics
{
    void Read(DocumentInput input, string text, DocumentFailureReason? reason, bool hasLegacyBackLayout = false);

    void Completed(DocumentInput input, ExtractionStatus status, DocumentFailureReason? reason,
        DocumentValidationOutcome? outcome = null);
}
