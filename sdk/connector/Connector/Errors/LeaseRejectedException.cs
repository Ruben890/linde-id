namespace LindeId.Connector.Errors;

/// <summary>La plataforma rechazó la concesión de trabajo; no autoriza repetir una consulta no idempotente.</summary>
public sealed class LeaseRejectedException() : Exception("Lease rejected.");
