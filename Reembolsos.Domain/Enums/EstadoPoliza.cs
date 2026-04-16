namespace Reembolsos.Domain.Enums;

/// <summary>
/// Estado de la póliza del asegurado.
/// Clasificación ADR-006: Interno — uso interno.
/// </summary>
public enum EstadoPoliza
{
    PENDIENTE_ACTIVACION,
    ACTIVA,
    SUSPENDIDA,
    CANCELADA
}
