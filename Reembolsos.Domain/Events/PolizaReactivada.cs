namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando la póliza de un asegurado es reactivada (RN-A09).
/// Nota: DocumentoAsegurado es PII (ADR-006) — aplicar masking en logs.
/// </summary>
/// <param name="DocumentoAsegurado">Documento del asegurado cuya póliza fue reactivada.</param>
/// <param name="ContadoresReseteados">True si la suspensión duró más de 90 días y se resetearon los contadores.</param>
public record PolizaReactivada(
    string DocumentoAsegurado,
    bool ContadoresReseteados
) : DomainEvent;
