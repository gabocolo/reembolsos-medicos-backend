using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Events;
using Reembolsos.Domain.Exceptions;
using Reembolsos.Domain.ValueObjects;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Agregado raíz que representa una solicitud de reembolso médico.
/// Contiene la máquina de estados del flujo de reembolso y el historial de transiciones.
/// </summary>
public class Reembolso
{
    // Mapa de transiciones válidas según la máquina de estados (L1 sección 4.1)
    private static readonly Dictionary<EstadoReembolso, HashSet<EstadoReembolso>> TransicionesPermitidas =
        new()
        {
            [EstadoReembolso.RADICADO]                  = new HashSet<EstadoReembolso> { EstadoReembolso.EN_REVISION_DOCUMENTAL },
            [EstadoReembolso.EN_REVISION_DOCUMENTAL]    = new HashSet<EstadoReembolso> { EstadoReembolso.EN_AUDITORIA_MEDICA, EstadoReembolso.DEVUELTO_POR_DOCUMENTOS },
            [EstadoReembolso.DEVUELTO_POR_DOCUMENTOS]   = new HashSet<EstadoReembolso> { EstadoReembolso.RADICADO },
            [EstadoReembolso.EN_AUDITORIA_MEDICA]       = new HashSet<EstadoReembolso> { EstadoReembolso.EN_VALIDACION_COBERTURA, EstadoReembolso.RECHAZADO_MEDICO },
            [EstadoReembolso.EN_VALIDACION_COBERTURA]   = new HashSet<EstadoReembolso> { EstadoReembolso.APROBADO, EstadoReembolso.RECHAZADO_COBERTURA },
            [EstadoReembolso.APROBADO]                  = new HashSet<EstadoReembolso> { EstadoReembolso.PAGADO },
            // Estados terminales — sin transiciones salientes
            [EstadoReembolso.RECHAZADO_MEDICO]          = new HashSet<EstadoReembolso>(),
            [EstadoReembolso.RECHAZADO_COBERTURA]       = new HashSet<EstadoReembolso>(),
            [EstadoReembolso.PAGADO]                    = new HashSet<EstadoReembolso>()
        };

    // Estados de rechazo que requieren motivo obligatorio (RN-R09)
    private static readonly HashSet<EstadoReembolso> EstadosRechazo =
        new() { EstadoReembolso.RECHAZADO_MEDICO, EstadoReembolso.RECHAZADO_COBERTURA };

    private readonly List<HistorialEstado> _historial = new();
    private readonly List<DomainEvent> _events = new();

    /// <summary>Identificador único del reembolso (UUID).</summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Factura que soporta el cobro. Inmutable post-radicación (RN-R12).
    /// Clasificación ADR-006: Interno.
    /// </summary>
    public Factura Factura { get; private set; } = null!;

    /// <summary>
    /// Documento del asegurado que radicó el reembolso.
    /// Clasificación ADR-006: Sensible (PII) — masking en logs.
    /// </summary>
    public string DocumentoAsegurado { get; private set; } = null!;

    /// <summary>Prestador que realizó el servicio. Clasificación ADR-006: Interno.</summary>
    public Prestador Prestador { get; private set; } = null!;

    /// <summary>Tipo de servicio médico. Clasificación ADR-006: Público.</summary>
    public TipoServicio TipoServicio { get; private set; }

    /// <summary>
    /// Diagnóstico médico asociado.
    /// Clasificación ADR-006: Sensible (PII-Salud) — [REDACTED] en logs.
    /// </summary>
    public Diagnostico Diagnostico { get; private set; } = null!;

    /// <summary>Fecha en que se prestó el servicio médico. Clasificación ADR-006: Interno.</summary>
    public DateOnly FechaServicio { get; private set; }

    /// <summary>Fecha y hora de radicación. Clasificación ADR-006: Interno.</summary>
    public DateTime FechaRadicacion { get; private set; }

    /// <summary>Valor total de la factura. Clasificación ADR-006: Confidencial.</summary>
    public decimal ValorFactura { get; private set; }

    /// <summary>Valor aprobado para reembolso (calculado en aprobación). Clasificación ADR-006: Confidencial.</summary>
    public decimal? ValorAprobado { get; private set; }

    /// <summary>Estado actual del reembolso en la máquina de estados. Clasificación ADR-006: Interno.</summary>
    public EstadoReembolso Estado { get; private set; }

    /// <summary>Motivo de rechazo (obligatorio en estados RECHAZADO_*). Clasificación ADR-006: Interno.</summary>
    public string? MotivoRechazo { get; private set; }

    /// <summary>Observaciones adicionales. Clasificación ADR-006: Interno.</summary>
    public string? Observaciones { get; private set; }

    /// <summary>Historial de transiciones de estado (RN-R13).</summary>
    public IReadOnlyList<HistorialEstado> Historial => _historial.AsReadOnly();

    /// <summary>Eventos de dominio pendientes de publicación.</summary>
    public IReadOnlyList<DomainEvent> RaisedEvents => _events.AsReadOnly();

    // Constructor privado — usar el factory method Radicar()
    private Reembolso() { }

    // Constructor protegido para EF Core
    protected Reembolso(bool _) { }

    /// <summary>
    /// Crea un nuevo reembolso en estado RADICADO con el historial inicial.
    /// Emite el evento <see cref="ReembolsoRadicado"/>.
    /// </summary>
    public static Reembolso Radicar(
        Factura factura,
        string documentoAsegurado,
        Prestador prestador,
        TipoServicio tipoServicio,
        Diagnostico diagnostico,
        DateOnly fechaServicio,
        decimal valorFactura)
    {
        var reembolso = new Reembolso
        {
            Id = Guid.NewGuid(),
            Factura = factura,
            DocumentoAsegurado = documentoAsegurado,
            Prestador = prestador,
            TipoServicio = tipoServicio,
            Diagnostico = diagnostico,
            FechaServicio = fechaServicio,
            FechaRadicacion = DateTime.UtcNow,
            ValorFactura = valorFactura,
            Estado = EstadoReembolso.RADICADO
        };

        // RN-R13: registrar la radicación inicial en el historial
        reembolso._historial.Add(new HistorialEstado(
            estadoAnterior: null,
            estadoNuevo: EstadoReembolso.RADICADO,
            responsable: "Sistema",
            observacion: "Radicación inicial del reembolso"));

        // Emitir evento de dominio
        reembolso._events.Add(new ReembolsoRadicado(reembolso.Id, documentoAsegurado, valorFactura));

        return reembolso;
    }

    /// <summary>
    /// Cambia el estado del reembolso a un nuevo estado permitido por la máquina de estados.
    /// Registra el cambio en el historial (RN-R13) y emite el evento correspondiente.
    /// </summary>
    /// <param name="nuevoEstado">Estado destino (RN-R08).</param>
    /// <param name="responsable">Persona o sistema que realiza el cambio.</param>
    /// <param name="motivoRechazo">Obligatorio si el estado destino es RECHAZADO_* (RN-R09).</param>
    /// <param name="observacion">Observación opcional del cambio.</param>
    /// <exception cref="InvalidStateTransitionException">Si la transición no está permitida.</exception>
    /// <exception cref="DomainException">Si el motivo es requerido y no fue proporcionado.</exception>
    public void CambiarEstado(
        EstadoReembolso nuevoEstado,
        string responsable,
        string? motivoRechazo = null,
        string? observacion = null)
    {
        // RN-R08: validar transición permitida
        if (!TransicionesPermitidas.TryGetValue(Estado, out var destinos) || !destinos.Contains(nuevoEstado))
            throw new InvalidStateTransitionException(Estado.ToString(), nuevoEstado.ToString());

        // RN-R09: rechazos requieren motivo obligatorio
        if (EstadosRechazo.Contains(nuevoEstado) && string.IsNullOrWhiteSpace(motivoRechazo))
            throw new DomainException($"El motivo de rechazo es obligatorio al cambiar al estado '{nuevoEstado}'.");

        var estadoAnterior = Estado;
        Estado = nuevoEstado;

        if (EstadosRechazo.Contains(nuevoEstado))
            MotivoRechazo = motivoRechazo;

        if (!string.IsNullOrWhiteSpace(observacion))
            Observaciones = observacion;

        // RN-R13: registrar en historial
        _historial.Add(new HistorialEstado(estadoAnterior, nuevoEstado, responsable, observacion));

        // Emitir evento correspondiente
        EmitirEventoDeEstado(nuevoEstado, motivoRechazo);
    }

    /// <summary>
    /// Aplica el cálculo de reembolso al aprobar (RN-R10, RN-R11).
    /// Debe llamarse desde el handler de aplicación antes de CambiarEstado a APROBADO,
    /// proporcionando los valores de la póliza del asegurado.
    /// </summary>
    /// <param name="deduciblePendiente">Deducible aún no consumido = DeducibleAnual - DeducibleConsumido.</param>
    /// <param name="copagoPorcentaje">Porcentaje de copago de la póliza (0-30).</param>
    /// <param name="topeRestante">Tope anual disponible = TopeAnual - ReembolsadoAnual.</param>
    /// <exception cref="DomainException">Si el tope restante es negativo.</exception>
    public void AprobarConCalculo(decimal deduciblePendiente, decimal copagoPorcentaje, decimal topeRestante)
    {
        if (topeRestante < 0)
            throw new DomainException("El tope restante de la póliza no puede ser negativo.");

        // RN-R11: cálculo de valor aprobado
        var valorDespuesDeducible = Math.Max(0m, ValorFactura - deduciblePendiente);
        var valorAprobado = valorDespuesDeducible * (1m - copagoPorcentaje / 100m);

        // RN-R10: cap por tope anual
        if (valorAprobado > topeRestante)
            valorAprobado = topeRestante;

        ValorAprobado = valorAprobado;
    }

    /// <summary>
    /// Limpia los eventos de dominio después de haberlos publicado.
    /// </summary>
    public void ClearRaisedEvents() => _events.Clear();

    private void EmitirEventoDeEstado(EstadoReembolso nuevoEstado, string? motivoRechazo)
    {
        switch (nuevoEstado)
        {
            case EstadoReembolso.APROBADO:
                _events.Add(new ReembolsoAprobado(Id, ValorAprobado ?? 0m));
                break;

            case EstadoReembolso.PAGADO:
                _events.Add(new ReembolsoPagado(Id, ValorAprobado ?? 0m));
                break;

            case EstadoReembolso.RECHAZADO_MEDICO:
                _events.Add(new ReembolsoRechazado(Id, motivoRechazo!, "MEDICO"));
                break;

            case EstadoReembolso.RECHAZADO_COBERTURA:
                _events.Add(new ReembolsoRechazado(Id, motivoRechazo!, "COBERTURA"));
                break;
        }
    }
}
