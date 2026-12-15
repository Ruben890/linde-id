using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Domain.Entities;
public sealed class ValidationJobRecord
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid VerificationId { get; private set; }
    public Guid ConnectorId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public string ProtectedRequest { get; private set; } = string.Empty;
    public string? ProtectedResult { get; private set; }
    public string? ResultHash { get; private set; }
    public JobState State { get; private set; }
    public Guid? LeaseId { get; private set; }
    public DateTimeOffset? LeaseUntil { get; private set; }
    public DateTimeOffset Deadline { get; private set; }
    public int DeliveryCount { get; private set; }
    public bool SafeToRetry { get; private set; }
    public long Version { get; private set; }

    public static ValidationJobRecord Create(Guid id, Guid tenant, Guid verification, Guid connector, Guid correlation, string request, DateTimeOffset deadline, bool safe)
    {
        if (new[]
        {
            id,
            tenant,
            verification,
            connector,
            correlation
        }.Any(value => value == Guid.Empty) || string.IsNullOrWhiteSpace(request))
        {
            throw new ArgumentException("Invalid job.");
        }

        return new()
        {
            Id = id,
            TenantId = tenant,
            VerificationId = verification,
            ConnectorId = connector,
            CorrelationId = correlation,
            ProtectedRequest = request,
            Deadline = deadline,
            SafeToRetry = safe,
            State = JobState.Pending,
            Version = 1
        };
    }

    public bool Lease(DateTimeOffset now, TimeSpan duration)
    {
        if (State is JobState.Completed or JobState.Cancelled or JobState.Expired or JobState.Uncertain)
        {
            return false;
        }

        if (Deadline <= now || DeliveryCount >= 3)
        {
            State = JobState.Expired;
            Version++;
            return false;
        }

        if (LeaseUntil > now)
        {
            return false;
        }

        if (State == JobState.Running && !SafeToRetry)
        {
            State = JobState.Uncertain;
            Version++;
            return false;
        }

        State = JobState.Leased;
        LeaseId = Guid.NewGuid();
        LeaseUntil = new[]
        {
            now.Add(duration),
            Deadline
        }.Min();
        DeliveryCount++;
        Version++;
        return true;
    }

    public bool Acknowledge(Guid lease, DateTimeOffset now)
    {
        if (LeaseId != lease || LeaseUntil <= now || State is not (JobState.Leased or JobState.Running))
        {
            return false;
        }

        State = JobState.Running;
        Version++;
        return true;
    }

    public bool Complete(Guid lease, DateTimeOffset now, string result, string hash)
    {
        if (State == JobState.Completed)
        {
            return LeaseId == lease && ResultHash == hash;
        }

        if (State != JobState.Running || LeaseId != lease || LeaseUntil <= now || Deadline <= now)
        {
            return false;
        }

        State = JobState.Completed;
        ProtectedResult = result;
        ResultHash = hash;
        Version++;
        return true;
    }

    public void Cancel()
    {
        if (State != JobState.Completed)
        {
            State = JobState.Cancelled;
            Version++;
        }
    }
}
