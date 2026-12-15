namespace LindeId.Connector.Errors;

/// <summary>Error estructural de configuración que impide iniciar el host.</summary>
public sealed class ConnectorConfigurationException(string message) : Exception(message);
