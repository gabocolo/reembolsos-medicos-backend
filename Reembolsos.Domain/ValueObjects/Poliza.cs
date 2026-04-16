using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Exceptions;

namespace Reembolsos.Domain.ValueObjects;

/// <summary>
/// Value object que representa la póliza de salud del asegurado.
/// Inmutable — cada operación de estado retorna una nueva instancia (record + with).
/// </summary>
public record Poliza
{
    // Mapa de transiciones válidas de la máquina de estados de la póliza
    private static readonly Dictionary<EstadoPoliza, HashSet<EstadoPoliza>> TransicionesPermitidas =
        new()
        {
            [EstadoPoliza.PENDIENTE_ACTIVACION] = new HashSet<EstadoPoliza> { EstadoPoliza.ACTIVA, EstadoPoliza.CANCELADA },
            [EstadoPoliza.ACTIVA]               = new HashSet<EstadoPoliza> { EstadoPoliza.SUSPENDIDA, EstadoPoliza.CANCELADA },
            [EstadoPoliza.SUSPENDIDA]           = new HashSet<EstadoPoliza> { EstadoPoliza.ACTIVA, EstadoPoliza.CANCELADA },
            [EstadoPoliza.CANCELADA]            = new HashSet<EstadoPoliza>()
        };

    // Estados que requieren motivo obligatorio (RN-A07)
    private static readonly HashSet<EstadoPoliza> EstadosQueRequierenMotivo =
        new() { EstadoPoliza.SUSPENDIDA, EstadoPoliza.CANCELADA };

    /// <summary>Número único de la póliza.</summary>
    public required string NumeroPoliza { get; init; }

    /// <summary>Plan de cobertura. Clasificación ADR-006: Interno.</summary>
    public Plan Plan { get; init; }

    /// <summary>Estado actual de la póliza. Clasificación ADR-006: Interno.</summary>
    public EstadoPoliza Estado { get; init; }

    /// <summary>Fecha de inicio de vigencia de la póliza.</summary>
    public DateOnly FechaInicio { get; init; }

    /// <summary>Fecha de fin de vigencia de la póliza.</summary>
    public DateOnly FechaFin { get; init; }

    /// <summary>Fecha de suspensión (nula si no está suspendida). Clasificación ADR-006: Interno.</summary>
    public DateOnly? FechaSuspension { get; init; }

    /// <summary>Días de carencia antes de cobertura.</summary>
    public int PeriodoCarenciaDias { get; init; }

    /// <summary>Monto anual que el asegurado paga antes de que el seguro cubra. Clasificación ADR-006: Confidencial.</summary>
    public decimal DeducibleAnual { get; init; }

    /// <summary>Monto del deducible ya consumido en el año. Clasificación ADR-006: Confidencial.</summary>
    public decimal DeducibleConsumido { get; init; }

    /// <summary>Monto máximo que la aseguradora reembolsa por año. Clasificación ADR-006: Confidencial.</summary>
    public decimal TopeAnual { get; init; }

    /// <summary>Total ya reembolsado en el año en curso. Clasificación ADR-006: Confidencial.</summary>
    public decimal ReembolsadoAnual { get; init; }

    /// <summary>Porcentaje que asume el asegurado después del deducible (0-30). Clasificación ADR-006: Confidencial.</summary>
    public int CopagoPorcentaje { get; init; }

    /// <summary>
    /// Preexistencias del asegurado.
    /// Clasificación ADR-006: Sensible (PII-Salud) — cifrado en reposo, NUNCA en logs.
    /// </summary>
    public string? Preexistencias { get; init; }

    /// <summary>Motivo del último cambio de estado (suspensión, cancelación). Clasificación ADR-006: Interno.</summary>
    public string? MotivoEstado { get; init; }

    /// <summary>
    /// Verifica si la transición al nuevo estado es válida.
    /// </summary>
    public bool CanTransitionTo(EstadoPoliza nuevoEstado)
    {
        return TransicionesPermitidas.TryGetValue(Estado, out var destinos)
               && destinos.Contains(nuevoEstado);
    }

    /// <summary>
    /// Retorna una nueva instancia de Poliza con el estado cambiado.
    /// Lanza <see cref="InvalidStateTransitionException"/> si la transición no es válida.
    /// Lanza <see cref="DomainException"/> si el motivo es requerido y no fue proporcionado (RN-A07).
    /// </summary>
    /// <param name="nuevoEstado">Estado destino.</param>
    /// <param name="motivo">Motivo del cambio (obligatorio para SUSPENDIDA y CANCELADA).</param>
    public Poliza CambiarEstado(EstadoPoliza nuevoEstado, string? motivo)
    {
        if (!CanTransitionTo(nuevoEstado))
            throw new InvalidStateTransitionException(Estado.ToString(), nuevoEstado.ToString());

        // RN-A07: suspender/cancelar requiere motivo obligatorio
        if (EstadosQueRequierenMotivo.Contains(nuevoEstado) && string.IsNullOrWhiteSpace(motivo))
            throw new DomainException($"El motivo es obligatorio para cambiar la póliza al estado '{nuevoEstado}'.");

        var fechaSuspension = nuevoEstado == EstadoPoliza.SUSPENDIDA
            ? DateOnly.FromDateTime(DateTime.UtcNow)
            : (DateOnly?)null;

        return this with
        {
            Estado = nuevoEstado,
            MotivoEstado = motivo,
            FechaSuspension = nuevoEstado == EstadoPoliza.SUSPENDIDA ? fechaSuspension : FechaSuspension
        };
    }

    /// <summary>
    /// Reactiva la póliza suspendida.
    /// Si la suspensión duró más de 90 días, resetea los contadores (RN-A09).
    /// </summary>
    /// <param name="hoy">Fecha actual para calcular los días de suspensión.</param>
    /// <returns>Nueva instancia de Poliza con estado ACTIVA.</returns>
    /// <exception cref="DomainException">Si la póliza no está en estado SUSPENDIDA.</exception>
    public Poliza Reactivar(DateOnly hoy)
    {
        if (Estado != EstadoPoliza.SUSPENDIDA)
            throw new DomainException($"Solo se puede reactivar una póliza que esté SUSPENDIDA. Estado actual: '{Estado}'.");

        // RN-A09: si la suspensión duró más de 90 días, resetear contadores
        var diasSuspendida = FechaSuspension.HasValue
            ? hoy.DayNumber - FechaSuspension.Value.DayNumber
            : 0;

        var resetearContadores = diasSuspendida > 90;

        return this with
        {
            Estado = EstadoPoliza.ACTIVA,
            MotivoEstado = null,
            FechaSuspension = null,
            DeducibleConsumido = resetearContadores ? 0m : DeducibleConsumido,
            ReembolsadoAnual = resetearContadores ? 0m : ReembolsadoAnual
        };
    }

    /// <summary>
    /// Calcula el valor a aprobar del reembolso aplicando deducible y copago (RN-R11).
    /// No modifica el estado — retorna los valores calculados sin efectos secundarios.
    /// </summary>
    /// <param name="valorFactura">Valor total de la factura médica.</param>
    /// <returns>Tupla con el deducible pendiente y el valor aprobado calculado.</returns>
    public (decimal deduciblePendiente, decimal valorAprobado) CalcularReembolso(decimal valorFactura)
    {
        // Paso 1: deducible pendiente = deducible anual - lo ya consumido
        var deduciblePendiente = DeducibleAnual - DeducibleConsumido;

        // Paso 2: lo que queda después de aplicar el deducible
        var valorDespuesDeducible = Math.Max(0m, valorFactura - deduciblePendiente);

        // Paso 3: aplicar copago
        var valorAprobado = valorDespuesDeducible * (1m - CopagoPorcentaje / 100m);

        // Paso 4-5: cap por tope anual
        var topeRestante = TopeAnual - ReembolsadoAnual;
        if (valorAprobado > topeRestante)
            valorAprobado = topeRestante;

        return (deduciblePendiente, valorAprobado);
    }

    /// <summary>
    /// Retorna una nueva instancia de Poliza con los contadores actualizados
    /// tras la aprobación de un reembolso (RN-R11).
    /// </summary>
    /// <param name="valorFactura">Valor de la factura para calcular el deducible consumido.</param>
    /// <param name="valorAprobado">Valor aprobado para incrementar el reembolsado anual.</param>
    public Poliza AplicarAprobacion(decimal valorFactura, decimal valorAprobado)
    {
        var deduciblePendiente = DeducibleAnual - DeducibleConsumido;
        var incrementoDeducible = Math.Min(valorFactura, deduciblePendiente);

        return this with
        {
            DeducibleConsumido = DeducibleConsumido + incrementoDeducible,
            ReembolsadoAnual = ReembolsadoAnual + valorAprobado
        };
    }
}
