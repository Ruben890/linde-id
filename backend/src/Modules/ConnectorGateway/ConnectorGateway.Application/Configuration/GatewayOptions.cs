namespace ConnectorGateway.Application.Configuration;

public sealed class GatewayOptions
{
    public int LeaseSeconds { get; set; } = 60;
    public int PollSeconds { get; set; } = 20;
    public string Redis { get; set; } = "127.0.0.1:6379,abortConnect=false";
}
