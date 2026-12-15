using Commons.Contracts.Documents.Events;

namespace Verification.Application.Constants.Events;

public static class DocumentProgressEvents
{
    public static string Name(DocumentProgressStage stage) => stage switch
    {
        DocumentProgressStage.Received => "verification.document_received",
        DocumentProgressStage.CompanyPending => "verification.company_pending",
        DocumentProgressStage.CompanyMatched => "verification.company_matched",
        DocumentProgressStage.CompanyRejected => "verification.company_rejected",
        DocumentProgressStage.CompanyUnavailable => "verification.company_unavailable",
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };
}
