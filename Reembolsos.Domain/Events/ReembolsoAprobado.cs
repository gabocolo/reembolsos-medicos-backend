namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando un reembolso es aprobado con cálculo de valor (RN-R11).
/// </summary>
public record ReembolsoAprobado(
    Guid ReembolsoId,
    decimal ValorAprobado
) : DomainEvent;
