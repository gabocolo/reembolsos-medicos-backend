namespace Reembolsos.Application.DTOs.Requests;

/// <summary>
/// DTO de entrada para cambiar el estado de la póliza de un asegurado.
/// Validado por <see cref="Validators.CambiarEstadoPolizaValidator"/>.
/// Reglas aplicadas: RN-A07, RN-A08, máquina de estados de póliza (L1 sección 4.2).
/// </summary>
public record CambiarEstadoPolizaRequest(
    string NuevoEstado,
    string? Motivo
);
