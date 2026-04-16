namespace Reembolsos.Application.DTOs.Responses;

/// <summary>
/// DTO de salida con los datos extraídos de una factura por Claude Vision API.
/// DLP: no contiene datos del asegurado, solo información de la factura (ADR-006, ADR-P002).
/// </summary>
public record FacturaEscaneadaResponse(
    string? NumeroFactura,
    string? NitPrestador,
    string? NombrePrestador,
    string? TipoServicio,
    string? DiagnosticoCodigo,
    string? DiagnosticoDescripcion,
    DateOnly? FechaServicio,
    decimal? ValorFactura,
    decimal Confianza
);
