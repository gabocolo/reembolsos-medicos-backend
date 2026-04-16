namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando la póliza de un asegurado es cancelada (RN-A07, RN-A08).
/// Nota: DocumentoAsegurado es PII (ADR-006) — aplicar masking en logs.
/// </summary>
public record PolizaCancelada(
    string DocumentoAsegurado,
    string Motivo
) : DomainEvent;
