using FluentValidation;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Validators;

/// <summary>
/// Valida la solicitud de actualización de datos editables de un asegurado.
/// El documento del registro que se actualiza se pasa en el constructor (no viene en el DTO).
/// Trazabilidad: RN-A03..RN-A05 (L1 sección 5.3).
/// ADR-P001: reglas async para verificar deducible consumido y monto reembolsado.
/// </summary>
public class ActualizarAseguradoValidator : AbstractValidator<ActualizarAseguradoRequest>
{
    private readonly IAseguradoRepository _repo;
    private readonly string _documento;

    /// <param name="repo">Repositorio de asegurados.</param>
    /// <param name="documentoAsegurado">Documento del asegurado que se está actualizando.</param>
    public ActualizarAseguradoValidator(IAseguradoRepository repo, string documentoAsegurado)
    {
        _repo = repo;
        _documento = documentoAsegurado;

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

        RuleFor(x => x.Plan)
            .NotEmpty().WithMessage("El plan es requerido.")
            .IsEnumName(typeof(Plan), caseSensitive: false)
            .WithMessage("El plan no es válido.");

        // RN-A03: copago entre 0% y 30%
        RuleFor(x => x.CopagoPorcentaje)
            .InclusiveBetween(0, 30)
            .WithMessage("El copago debe estar entre 0% y 30% (RN-A03).");

        // RN-A04: no bajar deducible por debajo de lo consumido
        RuleFor(x => x.DeducibleAnual)
            .MustAsync(async (request, value, ct) =>
                value >= await _repo.GetDeducibleConsumidoAsync(_documento, ct))
            .WithMessage("El deducible anual no puede ser menor al deducible ya consumido (RN-A04).");

        // RN-A05: no bajar tope por debajo de lo reembolsado
        RuleFor(x => x.TopeAnual)
            .MustAsync(async (request, value, ct) =>
                value >= await _repo.GetReembolsadoAnualAsync(_documento, ct))
            .WithMessage("El tope anual no puede ser menor al monto ya reembolsado (RN-A05).");
    }
}
