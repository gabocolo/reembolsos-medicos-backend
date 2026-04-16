namespace Reembolsos.Application.DTOs.Requests;

/// <summary>
/// DTO de entrada para cambiar el estado de un reembolso.
/// Validado por <see cref="Validators.CambiarEstadoReembolsoValidator"/>.
/// Reglas aplicadas: RN-R08, RN-R09.
/// </summary>
public record CambiarEstadoReembolsoRequest(
    string NuevoEstado,
    string Responsable,
    string? MotivoRechazo,
    string? Observacion
);
