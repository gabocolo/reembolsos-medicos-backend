using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Value object que representa el contrato de seguro de salud con plan, topes y deducible.
/// Inmutable en sus campos de configuración; DeducibleConsumido y ReembolsadoAnual
/// se actualizan mediante WithDeducibleConsumido / WithReembolsadoAnual para preservar inmutabilidad (ADR-001).
/// Clasificación DLP: campos financieros son Confidencial (ADR-006).
/// </summary>
public sealed class Poliza
{
    public string NumeroPoliza { get; private set; }
    public Plan Plan { get; private set; }
    public EstadoPoliza Estado { get; private set; }
    public DateOnly FechaInicio { get; private set; }
    public DateOnly FechaFin { get; private set; }
    public DateOnly? FechaSuspension { get; private set; }
    public int PeriodoCarenciaDias { get; private set; }

    /// <summary>Monto anual que el asegurado paga antes de que el seguro cubra. Confidencial.</summary>
    public decimal DeducibleAnual { get; private set; }

    /// <summary>Deducible ya consumido en el año en curso. Confidencial.</summary>
    public decimal DeducibleConsumido { get; private set; }

    /// <summary>Monto máximo que la aseguradora reembolsa por año. Confidencial.</summary>
    public decimal TopeAnual { get; private set; }

    /// <summary>Monto ya reembolsado en el año en curso. Confidencial.</summary>
    public decimal ReembolsadoAnual { get; private set; }

    /// <summary>Porcentaje del valor que asume el asegurado después del deducible. Confidencial.</summary>
    public int CopagoPorcentaje { get; private set; }

    /// <summary>Preexistencias de salud. Clasificación: PII-Salud — cifrado en reposo, nunca en logs (ADR-006).</summary>
    public string? Preexistencias { get; private set; }

    public string? MotivoEstado { get; private set; }

    // Constructor principal para uso en Application/Infrastructure
    public Poliza(
        string numeroPoliza,
        Plan plan,
        EstadoPoliza estado,
        DateOnly fechaInicio,
        DateOnly fechaFin,
        DateOnly? fechaSuspension,
        int periodoCarenciaDias,
        decimal deducibleAnual,
        decimal deducibleConsumido,
        decimal topeAnual,
        decimal reembolsadoAnual,
        int copagoPorcentaje,
        string? preexistencias,
        string? motivoEstado)
    {
        NumeroPoliza = numeroPoliza;
        Plan = plan;
        Estado = estado;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
        FechaSuspension = fechaSuspension;
        PeriodoCarenciaDias = periodoCarenciaDias;
        DeducibleAnual = deducibleAnual;
        DeducibleConsumido = deducibleConsumido;
        TopeAnual = topeAnual;
        ReembolsadoAnual = reembolsadoAnual;
        CopagoPorcentaje = copagoPorcentaje;
        Preexistencias = preexistencias;
        MotivoEstado = motivoEstado;
    }

    // Constructor sin parámetros para EF Core
    private Poliza() { NumeroPoliza = string.Empty; }

    /// <summary>Actualiza el estado de la póliza y su motivo.</summary>
    public void ActualizarEstado(EstadoPoliza nuevoEstado, string? motivo = null, DateOnly? fechaSuspension = null)
    {
        Estado = nuevoEstado;
        MotivoEstado = motivo;
        if (fechaSuspension.HasValue)
            FechaSuspension = fechaSuspension;
    }

    /// <summary>
    /// Aplica el deducible y actualiza los contadores después de una aprobación.
    /// RN-R11: calculo automático en aprobación.
    /// </summary>
    public void AplicarAprobacion(decimal incrementoDeducible, decimal incrementoReembolsado)
    {
        DeducibleConsumido += incrementoDeducible;
        ReembolsadoAnual += incrementoReembolsado;
    }

    /// <summary>
    /// Resetea contadores anuales. Se aplica al reactivar tras más de 90 días suspendida (RN-A09).
    /// </summary>
    public void ResetearContadores()
    {
        DeducibleConsumido = 0;
        ReembolsadoAnual = 0;
    }
}
