namespace Reembolsos.Domain.Events;

/// <summary>
/// Evento emitido cuando un reembolso aprobado es marcado como pagado.
/// </summary>
public record ReembolsoPagado(
    Guid ReembolsoId,
    decimal ValorAprobado
) : DomainEvent;
