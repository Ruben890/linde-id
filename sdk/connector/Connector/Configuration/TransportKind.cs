namespace LindeId.Connector.Configuration;

/// <summary>Transporte de comunicación saliente con el Gateway.</summary>
public enum TransportKind
{
    /// <summary>Streaming gRPC saliente.</summary>
    Grpc,

    /// <summary>REST long polling saliente.</summary>
    Rest
}
