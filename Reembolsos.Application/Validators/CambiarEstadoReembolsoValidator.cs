using FluentValidation;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Validators;

/// <summary>
/// Valida la solicitud de cambio de estado de un reembolso.
/// Implementa la máquina de estados definida en L1 sección 4.1.
/// Trazabilidad: RN-R08, RN-R09.
/// ADR-P001: regla async para consultar el estado actual en repositorio.
/// </summary>
public class CambiarEstadoReembolsoValidator : AbstractValidator<CambiarEstadoReembolsoRequest>
{
    private readonly IReembolsoRepository _repo;
    private readonly Guid _reembolsoId;

    /// <summary>
    /// Mapa de transiciones permitidas según la máquina de estados del reembolso (L1 sección 4.1).
    /// </summary>
    private static readonly Dictionary<EstadoReembolso, IReadOnlySet<EstadoReembolso>> TransicionesPermitidas =
        new()
        {
            [EstadoReembolso.RADICADO] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.EN_REVISION_DOCUMENTAL
            },
            [EstadoReembolso.EN_REVISION_DOCUMENTAL] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.EN_AUDITORIA_MEDICA,
                EstadoReembolso.DEVUELTO_POR_DOCUMENTOS
            },
            [EstadoReembolso.DEVUELTO_POR_DOCUMENTOS] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.RADICADO
            },
            [EstadoReembolso.EN_AUDITORIA_MEDICA] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.EN_VALIDACION_COBERTURA,
                EstadoReembolso.RECHAZADO_MEDICO
            },
            [EstadoReembolso.EN_VALIDACION_COBERTURA] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.APROBADO,
                EstadoReembolso.RECHAZADO_COBERTURA
            },
            [EstadoReembolso.APROBADO] = new HashSet<EstadoReembolso>
            {
                EstadoReembolso.PAGADO
            }
            // RECHAZADO_MEDICO, RECHAZADO_COBERTURA y PAGADO son estados finales sin transiciones
        };

    /// <param name="repo">Repositorio de reembolsos.</param>
    /// <param name="reembolsoId">Identificador del reembolso que se está transicionando.</param>
    public CambiarEstadoReembolsoValidator(IReembolsoRepository repo, Guid reembolsoId)
    {
        _repo = repo;
        _reembolsoId = reembolsoId;

        // RN-R08: solo transiciones permitidas en la máquina de estados
        RuleFor(x => x.NuevoEstado)
            .NotEmpty().WithMessage("El nuevo estado es requerido.")
            .IsEnumName(typeof(EstadoReembolso), caseSensitive: false)
            .WithMessage("El estado indicado no es válido.")
            .MustAsync(async (request, nuevoEstado, ct) =>
            {
                if (!Enum.TryParse<EstadoReembolso>(nuevoEstado, ignoreCase: true, out var estadoDestino))
                    return false;

                var estadoActual = await _repo.GetEstadoActualAsync(_reembolsoId, ct);
                return estadoActual.HasValue
                    && TransicionesPermitidas.TryGetValue(estadoActual.Value, out var permitidos)
                    && permitidos.Contains(estadoDestino);
            })
            .WithMessage("Transición de estado no permitida (RN-R08).");

        RuleFor(x => x.Responsable)
            .NotEmpty().WithMessage("El responsable del cambio es requerido.");

        // RN-R09: rechazos requieren motivo obligatorio
        RuleFor(x => x.MotivoRechazo)
            .NotEmpty()
            .WithMessage("El motivo de rechazo es obligatorio al rechazar un reembolso (RN-R09).")
            .When(x => x.NuevoEstado is "RECHAZADO_MEDICO" or "RECHAZADO_COBERTURA");
    }

    /// <summary>
    /// Expone el mapa de transiciones para uso en otros componentes (ej. UI para mostrar estados disponibles).
    /// </summary>
    public static IReadOnlyDictionary<EstadoReembolso, IReadOnlySet<EstadoReembolso>> ObtenerTransicionesPermitidas()
        => TransicionesPermitidas;
}
