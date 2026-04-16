namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando un reembolso es rechazado (médico o por cobertura).
/// </summary>
/// <param name="ReembolsoId">Identificador del reembolso rechazado.</param>
/// <param name="Motivo">Motivo del rechazo (no contiene PII por política DLP ADR-006).</param>
/// <param name="TipoRechazo">Tipo de rechazo: 'MEDICO' o 'COBERTURA'.</param>
public record ReembolsoRechazado(
    Guid ReembolsoId,
    string Motivo,
    string TipoRechazo
) : DomainEvent;
