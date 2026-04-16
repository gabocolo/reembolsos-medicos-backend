using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Entidad que registra cada transición de estado de un reembolso.
/// RN-R13: cada cambio de estado genera una entrada en el historial.
/// </summary>
public class HistorialEstado
{
    public int Id { get; private set; }

    /// <summary>Estado anterior. Null en la primera transición (radicación inicial).</summary>
    public EstadoReembolso? EstadoAnterior { get; private set; }

    public EstadoReembolso EstadoNuevo { get; private set; }
    public string Responsable { get; private set; }
    public DateTime Fecha { get; private set; }
    public string? Observacion { get; private set; }

    public HistorialEstado(
        EstadoReembolso? estadoAnterior,
        EstadoReembolso estadoNuevo,
        string responsable,
        DateTime fecha,
        string? observacion = null)
    {
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        Responsable = responsable;
        Fecha = fecha;
        Observacion = observacion;
    }

    // Constructor sin parámetros para EF Core
    private HistorialEstado()
    {
        Responsable = string.Empty;
        EstadoNuevo = EstadoReembolso.RADICADO;
    }
}
