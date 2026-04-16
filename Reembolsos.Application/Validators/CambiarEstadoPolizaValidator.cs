using FluentValidation;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Validators;

/// <summary>
/// Valida la solicitud de cambio de estado de la póliza de un asegurado.
/// Implementa la máquina de estados de póliza definida en L1 sección 4.2.
/// Trazabilidad: RN-A07, RN-A08, máquina de estados póliza.
/// ADR-P001: regla async para verificar reembolsos en trámite.
/// </summary>
public class CambiarEstadoPolizaValidator : AbstractValidator<CambiarEstadoPolizaRequest>
{
    private readonly IAseguradoRepository _repo;
    private readonly string _documento;
    private readonly EstadoPoliza _estadoActual;

    /// <summary>
    /// Mapa de transiciones permitidas para la póliza según L1 sección 4.2.
    /// </summary>
    private static readonly Dictionary<EstadoPoliza, IReadOnlySet<EstadoPoliza>> TransicionesPermitidas =
        new()
        {
            [EstadoPoliza.PENDIENTE_ACTIVACION] = new HashSet<EstadoPoliza>
            {
                EstadoPoliza.ACTIVA,
                EstadoPoliza.CANCELADA
            },
            [EstadoPoliza.ACTIVA] = new HashSet<EstadoPoliza>
            {
                EstadoPoliza.SUSPENDIDA,
                EstadoPoliza.CANCELADA
            },
            [EstadoPoliza.SUSPENDIDA] = new HashSet<EstadoPoliza>
            {
                EstadoPoliza.ACTIVA,
                EstadoPoliza.CANCELADA
            }
            // CANCELADA es estado final sin transiciones
        };

    /// <param name="repo">Repositorio de asegurados.</param>
    /// <param name="documentoAsegurado">Documento del asegurado cuya póliza se cambia.</param>
    /// <param name="estadoActual">Estado actual de la póliza antes del cambio.</param>
    public CambiarEstadoPolizaValidator(
        IAseguradoRepository repo,
        string documentoAsegurado,
        EstadoPoliza estadoActual)
    {
        _repo = repo;
        _documento = documentoAsegurado;
        _estadoActual = estadoActual;

        RuleFor(x => x.NuevoEstado)
            .NotEmpty().WithMessage("El nuevo estado de la póliza es requerido.")
            .IsEnumName(typeof(EstadoPoliza), caseSensitive: false)
            .WithMessage("El estado de póliza indicado no es válido.")
            // Validar transición permitida (síncrono — el estado actual viene en el constructor)
            .Must(nuevoEstado =>
            {
                if (!Enum.TryParse<EstadoPoliza>(nuevoEstado, ignoreCase: true, out var destino))
                    return false;
                return TransicionesPermitidas.TryGetValue(_estadoActual, out var permitidos)
                    && permitidos.Contains(destino);
            })
            .WithMessage("Transición de póliza no permitida.");

        // RN-A07: suspender o cancelar requiere motivo obligatorio
        RuleFor(x => x.Motivo)
            .NotEmpty()
            .WithMessage("El motivo es obligatorio al suspender o cancelar la póliza (RN-A07).")
            .When(x => x.NuevoEstado is "SUSPENDIDA" or "CANCELADA");

        // RN-A08: no cancelar si hay reembolsos en trámite (validación async)
        RuleFor(x => x)
            .CustomAsync(async (req, ctx, ct) =>
            {
                if (req.NuevoEstado?.Equals("CANCELADA", StringComparison.OrdinalIgnoreCase) == true
                    && await _repo.HasReembolsosEnTramiteAsync(_documento, ct))
                {
                    ctx.AddFailure(nameof(req.Motivo),
                        "No se puede cancelar la póliza con reembolsos en trámite (RN-A08).");
                }
            });
    }

    /// <summary>
    /// Expone el mapa de transiciones para uso en otros componentes.
    /// </summary>
    public static IReadOnlyDictionary<EstadoPoliza, IReadOnlySet<EstadoPoliza>> ObtenerTransicionesPermitidas()
        => TransicionesPermitidas;
}
