namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando la póliza de un asegurado es suspendida (RN-A07).
/// Nota: DocumentoAsegurado es PII (ADR-006) — aplicar masking en logs.
/// </summary>
public record PolizaSuspendida(
    string DocumentoAsegurado,
    string Motivo
) : DomainEvent;
