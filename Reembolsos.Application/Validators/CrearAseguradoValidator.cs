using FluentValidation;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Validators;

/// <summary>
/// Valida la solicitud de creación de un nuevo asegurado.
/// Trazabilidad: RN-A01..RN-A03 (L1 sección 5.3).
/// ADR-P001: FluentValidation con reglas async para unicidad.
/// </summary>
public class CrearAseguradoValidator : AbstractValidator<CrearAseguradoRequest>
{
    private readonly IAseguradoRepository _repo;

    public CrearAseguradoValidator(IAseguradoRepository repo)
    {
        _repo = repo;

        RuleFor(x => x.TipoDocumento)
            .NotEmpty().WithMessage("El tipo de documento es requerido.")
            .IsEnumName(typeof(TipoDocumento), caseSensitive: false)
            .WithMessage("El tipo de documento no es válido.");

        // RN-A01: documento entre 6 y 12 caracteres, único
        RuleFor(x => x.Documento)
            .NotEmpty().WithMessage("El documento es requerido.")
            .Length(6, 12).WithMessage("El documento debe tener entre 6 y 12 caracteres (RN-A01).")
            .MustAsync(async (doc, ct) =>
                !await _repo.ExistsDocumentoAsync(doc, ct))
            .WithMessage("Ya existe un asegurado con ese documento (RN-A01).");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es requerido.");

        RuleFor(x => x.FechaNacimiento)
            .Must(d => d < DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("La fecha de nacimiento debe ser anterior a hoy.");

        RuleFor(x => x.Genero)
            .NotEmpty().WithMessage("El género es requerido.")
            .IsEnumName(typeof(Genero), caseSensitive: false)
            .WithMessage("El género no es válido.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es requerido.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.");

        RuleFor(x => x.Telefono)
            .NotEmpty().WithMessage("El teléfono es requerido.");

        // RN-A02: número de póliza único
        RuleFor(x => x.NumeroPoliza)
            .NotEmpty().WithMessage("El número de póliza es requerido.")
            .MustAsync(async (poliza, ct) =>
                !await _repo.ExistsNumeroPolizaAsync(poliza, ct))
            .WithMessage("Ya existe una póliza con ese número (RN-A02).");

        RuleFor(x => x.Plan)
            .NotEmpty().WithMessage("El plan es requerido.")
            .IsEnumName(typeof(Plan), caseSensitive: false)
            .WithMessage("El plan no es válido.");

        // RN-A03: copago entre 0% y 30%
        RuleFor(x => x.CopagoPorcentaje)
            .InclusiveBetween(0, 30)
            .WithMessage("El copago debe estar entre 0% y 30% (RN-A03).");

        RuleFor(x => x.DeducibleAnual)
            .GreaterThanOrEqualTo(0).WithMessage("El deducible anual no puede ser negativo.");

        RuleFor(x => x.TopeAnual)
            .GreaterThan(0).WithMessage("El tope anual debe ser mayor a cero.");
    }
}
