using LindeId.Connector.Documents.Policies.Enums;

namespace LindeId.Connector.Documents.Policies.DTOs;

/// <summary>Resultado de la política empresarial; no es una decisión de autenticidad.</summary>
public sealed record DocumentAcceptanceResult(DocumentAcceptanceDecision Decision, DocumentAcceptanceReason Reason);
