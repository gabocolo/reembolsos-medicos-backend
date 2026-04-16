namespace Reembolsos.Application.DTOs.Responses;

/// <summary>
/// DTO de salida con los datos de un reembolso médico.
/// DLP: DiagnosticoCodigo/Descripcion son PII-Salud — incluir solo en respuesta individual,
/// no en listados generales (ADR-006 sección 6.2).
/// </summary>
public record ReembolsoResponse(
    Guid Id,
    string NumeroFactura,
    string DocumentoAsegurado,
    string NitPrestador,
    string NombrePrestador,
    string TipoServicio,
    string DiagnosticoCodigo,
    string DiagnosticoDescripcion,
    DateOnly FechaServicio,
    DateTime FechaRadicacion,
    decimal ValorFactura,
    decimal? ValorAprobado,
    string Estado,
    string? MotivoRechazo,
    string? Observaciones
);
