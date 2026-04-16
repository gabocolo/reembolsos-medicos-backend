namespace Reembolsos.Application.DTOs.Responses;

/// <summary>
/// DTO de salida con los datos completos de un asegurado y su póliza.
/// DLP: incluye PII — solo exponer en endpoints autorizados (ADR-006 sección 6.2).
/// </summary>
public record AseguradoResponse(
    int Id,
    string TipoDocumento,
    string Documento,
    string Nombre,
    DateOnly FechaNacimiento,
    string Genero,
    string Email,
    string Telefono,
    string NumeroPoliza,
    string Plan,
    string EstadoPoliza,
    DateOnly FechaInicioPoliza,
    DateOnly FechaFinPoliza,
    int PeriodoCarenciaDias,
    decimal DeducibleAnual,
    decimal DeducibleConsumido,
    decimal TopeAnual,
    decimal ReembolsadoAnual,
    int CopagoPorcentaje,
    string? Preexistencias,
    string? MotivoEstado
);
