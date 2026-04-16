using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Entidad que registra cada transición de estado de un reembolso (RN-R13).
/// Solo puede ser creada por el agregado Reembolso (constructor internal).
/// Clasificación ADR-006: Interno.
/// </summary>
public class HistorialEstado
{
    /// <summary>
    /// Identificador de la entrada de historial.
    /// Setter protected para que EF Core pueda asignar el valor generado por la BD.
    /// </summary>
    public int Id { get; protected set; }

    /// <summary>
    /// Estado anterior al cambio. Null en la primera transición (radicación inicial).
    /// </summary>
    public EstadoReembolso? EstadoAnterior { get; private set; }

    /// <summary>Nuevo estado tras el cambio.</summary>
    public EstadoReembolso EstadoNuevo { get; private set; }

    /// <summary>Responsable que realizó la transición de estado.</summary>
    public string Responsable { get; private set; }

    /// <summary>Fecha y hora UTC del cambio de estado.</summary>
    public DateTime Fecha { get; private set; }

    /// <summary>Observación opcional asociada al cambio de estado.</summary>
    public string? Observacion { get; private set; }

    // Constructor internal: solo el agregado Reembolso puede crear instancias
    internal HistorialEstado(
        EstadoReembolso? estadoAnterior,
        EstadoReembolso estadoNuevo,
        string responsable,
        string? observacion)
    {
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        Responsable = responsable;
        Observacion = observacion;
        Fecha = DateTime.UtcNow;
    }

    // Constructor protegido para EF Core
    protected HistorialEstado()
    {
        Responsable = string.Empty;
    }
}
