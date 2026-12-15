using Verification.Domain.Entities.Captures;
namespace Verification.Application.Interfaces.Storage;

public interface IBlobStorage
{
    Uri Authorize(Capture capture);

    IReadOnlyDictionary<string, string> UploadHeaders(Capture capture);

    Task<string> VerifyAndSnapshotAsync(Capture capture, CancellationToken cancellationToken);
}
