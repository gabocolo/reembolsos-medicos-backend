namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando un reembolso es radicado exitosamente.
/// Nota: DocumentoAsegurado es PII (ADR-006) — el suscriptor es responsable
/// de aplicar masking al registrar este dato en logs.
/// </summary>
public record ReembolsoRadicado(
    Guid ReembolsoId,
    string DocumentoAsegurado,
    decimal ValorFactura
) : DomainEvent;
