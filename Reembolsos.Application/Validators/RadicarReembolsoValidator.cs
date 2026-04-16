using FluentValidation;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Validators;

/// <summary>
/// Valida la solicitud de radicación de un reembolso médico.
/// Trazabilidad: RN-R01..RN-R07 (L1 sección 5.1).
/// ADR-P001: FluentValidation con reglas async para consultas a repositorio.
/// </summary>
public class RadicarReembolsoValidator : AbstractValidator<RadicarReembolsoRequest>
{
    private readonly IAseguradoRepository _aseguradoRepo;
    private readonly IReembolsoRepository _reembolsoRepo;

    public RadicarReembolsoValidator(
        IAseguradoRepository aseguradoRepo,
        IReembolsoRepository reembolsoRepo)
    {
        _aseguradoRepo = aseguradoRepo;
        _reembolsoRepo = reembolsoRepo;

        // RN-R04: número de factura requerido y único
        RuleFor(x => x.NumeroFactura)
            .NotEmpty().WithMessage("El número de factura es requerido.")
            .MustAsync(async (numero, ct) =>
                !await _reembolsoRepo.ExistsNumeroFacturaAsync(numero, ct))
            .WithMessage("El número de factura ya existe. Verifique si ya fue radicado (RN-R04).");

        // RN-A01: documento válido; RN-R01: póliza activa
        RuleFor(x => x.DocumentoAsegurado)
            .NotEmpty().WithMessage("El documento del asegurado es requerido.")
            .Length(6, 12).WithMessage("El documento debe tener entre 6 y 12 caracteres (RN-A01).")
            .MustAsync(async (documento, ct) =>
            {
                // RN-R01: la póliza del asegurado debe estar ACTIVA al radicar
                var asegurado = await _aseguradoRepo.GetByDocumentoAsync(documento, ct);
                return asegurado?.Poliza.Estado == EstadoPoliza.ACTIVA;
            })
            .WithMessage("La póliza del asegurado no está activa (RN-R01).");

        // RN-R05: NIT del prestador debe tener 9-10 dígitos
        RuleFor(x => x.NitPrestador)
            .NotEmpty().WithMessage("El NIT del prestador es requerido.")
            .Matches(@"^\d{9,10}$").WithMessage("El NIT del prestador debe tener 9 o 10 dígitos numéricos (RN-R05).");

        RuleFor(x => x.NombrePrestador)
            .NotEmpty().WithMessage("El nombre del prestador es requerido.");

        // RN-R06: tipo de servicio debe ser un valor del enum TipoServicio
        RuleFor(x => x.TipoServicio)
            .NotEmpty().WithMessage("El tipo de servicio es requerido.")
            .IsEnumName(typeof(TipoServicio), caseSensitive: false)
            .WithMessage("El tipo de servicio no es válido (RN-R06).");

        RuleFor(x => x.DiagnosticoCodigo)
            .NotEmpty().WithMessage("El código de diagnóstico CIE-10 es requerido.");

        RuleFor(x => x.DiagnosticoDescripcion)
            .NotEmpty().WithMessage("La descripción del diagnóstico es requerida.");

        RuleFor(x => x.FechaServicio)
            // RN-R03: la fecha de servicio no puede ser futura
            .Must(f => f <= DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("La fecha de servicio no puede ser futura (RN-R03).")
            // RN-R02: factura no puede tener más de 30 días desde el servicio
            .Must(f => (DateOnly.FromDateTime(DateTime.Today).DayNumber - f.DayNumber) <= 30)
            .WithMessage("La factura no puede tener más de 30 días desde la fecha de servicio (RN-R02).");

        // RN-R07: valor de factura debe ser mayor a cero
        RuleFor(x => x.ValorFactura)
            .GreaterThan(0).WithMessage("El valor de la factura debe ser mayor a cero (RN-R07).");
    }
}
