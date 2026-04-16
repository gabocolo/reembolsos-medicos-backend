namespace Reembolsos.Application.DTOs.Requests;

/// <summary>
/// DTO de entrada para crear un nuevo asegurado.
/// Validado por <see cref="Validators.CrearAseguradoValidator"/>.
/// Reglas aplicadas: RN-A01..RN-A03.
/// </summary>
public record CrearAseguradoRequest(
    string TipoDocumento,
    string Documento,
    string Nombre,
    DateOnly FechaNacimiento,
    string Genero,
    string Email,
    string Telefono,
    string NumeroPoliza,
    string Plan,
    int PeriodoCarenciaDias,
    decimal DeducibleAnual,
    decimal TopeAnual,
    int CopagoPorcentaje,
    string? Preexistencias
);
