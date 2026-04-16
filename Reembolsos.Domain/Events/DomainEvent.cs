namespace Reembolsos.Domain.Events;

/// <summary>
/// Clase base para todos los eventos de dominio.
/// Se usa record para igualdad estructural, útil en tests.
/// Los eventos se publican DESPUÉS de la persistencia exitosa (ADR-001).
/// </summary>
public abstract record DomainEvent
{
    /// <summary>Identificador único del evento.</summary>
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>Momento UTC en que ocurrió el evento.</summary>
    public DateTime OcurredAt { get; init; } = DateTime.UtcNow;
}
