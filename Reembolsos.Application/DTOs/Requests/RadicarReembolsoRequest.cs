namespace Reembolsos.Application.DTOs.Requests;

/// <summary>
/// DTO de entrada para radicar un reembolso médico.
/// Validado por <see cref="Validators.RadicarReembolsoValidator"/>.
/// Reglas aplicadas: RN-R01..RN-R07.
/// </summary>
public record RadicarReembolsoRequest(
    string NumeroFactura,
    string DocumentoAsegurado,
    string NitPrestador,
    string NombrePrestador,
    string TipoServicio,
    string DiagnosticoCodigo,
    string DiagnosticoDescripcion,
    DateOnly FechaServicio,
    decimal ValorFactura
);
