namespace Reembolsos.Domain.Enums;

/// <summary>
/// Estados posibles de una póliza de salud.
/// Transiciones permitidas definidas en L1 sección 4.2.
/// </summary>
public enum EstadoPoliza
{
    PENDIENTE_ACTIVACION,
    ACTIVA,
    SUSPENDIDA,
    CANCELADA
}
