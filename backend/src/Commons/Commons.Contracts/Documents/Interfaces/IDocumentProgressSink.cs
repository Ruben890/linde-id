using Commons.Contracts.Documents.Events;

namespace Commons.Contracts.Documents.Interfaces;

public interface IDocumentProgressSink
{
    Task ReportAsync(DocumentProgressUpdate update, CancellationToken cancellationToken);
}
