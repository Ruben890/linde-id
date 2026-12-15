using Commons.Application.Interfaces.Persistence;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;
using Verification.Application.DTOs.Auditing;
using Verification.Application.DTOs.Operations;
namespace Verification.Application.Interfaces.Persistence;

// Session persistence participates in one shared unit of work.
public interface ISessionOperationStore : IUnitOfWork
{
    Task BeginAsync(Guid tenantId, string operationLock, CancellationToken cancellationToken);

    Task LockSessionAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken);

    Task LockReferenceAsync(Guid tenantId, string referenceHash, CancellationToken cancellationToken);

    Task<StoredOperation?> FindAsync(OperationContext context, CancellationToken cancellationToken);

    void Record(OperationContext context, Result<SessionSnapshot> result);

    void Audit(SessionAudit entry);

}
