namespace Reembolsos.Application.DTOs.Responses;

/// <summary>
/// DTO de salida con los datos de una entrada del historial de estados de un reembolso.
/// </summary>
public record HistorialEstadoResponse(
    int Id,
    string? EstadoAnterior,
    string EstadoNuevo,
    string Responsable,
    DateTime Fecha,
    string? Observacion
);
