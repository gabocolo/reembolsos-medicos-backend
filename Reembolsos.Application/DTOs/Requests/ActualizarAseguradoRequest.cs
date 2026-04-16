namespace Reembolsos.Application.DTOs.Requests;

/// <summary>
/// DTO de entrada para actualizar datos editables de un asegurado.
/// Validado por <see cref="Validators.ActualizarAseguradoValidator"/>.
/// Reglas aplicadas: RN-A03..RN-A05.
/// NOTA: Documento y TipoDocumento NO se incluyen — son inmutables post-creación (RN-A06).
/// </summary>
public record ActualizarAseguradoRequest(
    string Nombre,
    DateOnly FechaNacimiento,
    string Genero,
    string Email,
    string Telefono,
    string Plan,
    int PeriodoCarenciaDias,
    decimal DeducibleAnual,
    decimal TopeAnual,
    int CopagoPorcentaje,
    string? Preexistencias
);
