namespace ConnectorGateway.Domain.Enums;
public enum JobState
{
    Pending,
    Leased,
    Running,
    Completed,
    Cancelled,
    Expired,
    Uncertain
}
