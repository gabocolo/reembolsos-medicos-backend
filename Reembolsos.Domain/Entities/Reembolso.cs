using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Agregado raíz que representa una solicitud de reembolso médico.
/// Clasificación DLP: contiene datos Confidencial y PII-Salud — ver ADR-006 y L1 sección 7.2.
/// RN-R12: campos de factura son inmutables después de radicados.
/// RN-R13: cada cambio de estado genera entrada en Historial.
/// </summary>
public class Reembolso
{
    public Guid Id { get; private set; }

    /// <summary>Factura que soporta el cobro. Inmutable post-radicación (RN-R12).</summary>
    public Factura Factura { get; private set; }

    /// <summary>Documento del asegurado titular. PII — masking en logs (ADR-006).</summary>
    public string DocumentoAsegurado { get; private set; }

    /// <summary>Prestador de salud que atendió al asegurado.</summary>
    public Prestador Prestador { get; private set; }

    public TipoServicio TipoServicio { get; private set; }

    /// <summary>Diagnóstico CIE-10. PII-Salud — nunca en logs (ADR-006).</summary>
    public Diagnostico Diagnostico { get; private set; }

    public DateOnly FechaServicio { get; private set; }
    public DateTime FechaRadicacion { get; private set; }

    /// <summary>Valor de la factura. Confidencial.</summary>
    public decimal ValorFactura { get; private set; }

    /// <summary>Valor aprobado tras cálculo (RN-R11). Confidencial. Null hasta aprobación.</summary>
    public decimal? ValorAprobado { get; private set; }

    public EstadoReembolso Estado { get; private set; }
    public string? MotivoRechazo { get; private set; }
    public string? Observaciones { get; private set; }

    public List<HistorialEstado> Historial { get; private set; } = new();

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Reembolso(
        Factura factura,
        string documentoAsegurado,
        Prestador prestador,
        TipoServicio tipoServicio,
        Diagnostico diagnostico,
        DateOnly fechaServicio,
        decimal valorFactura)
    {
        Id = Guid.NewGuid();
        Factura = factura;
        DocumentoAsegurado = documentoAsegurado;
        Prestador = prestador;
        TipoServicio = tipoServicio;
        Diagnostico = diagnostico;
        FechaServicio = fechaServicio;
        FechaRadicacion = DateTime.UtcNow;
        ValorFactura = valorFactura;
        Estado = EstadoReembolso.RADICADO;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    // Constructor sin parámetros para EF Core
    private Reembolso()
    {
        Factura = null!;
        DocumentoAsegurado = string.Empty;
        Prestador = null!;
        Diagnostico = null!;
    }

    /// <summary>
    /// Cambia el estado del reembolso y registra la transición en el historial.
    /// RN-R08: solo transiciones permitidas (validadas en el validator).
    /// RN-R13: genera entrada en historial.
    /// </summary>
    public void CambiarEstado(
        EstadoReembolso nuevoEstado,
        string responsable,
        string? motivoRechazo = null,
        string? observacion = null,
        decimal? valorAprobado = null)
    {
        var estadoAnterior = Estado;
        Estado = nuevoEstado;
        MotivoRechazo = motivoRechazo;
        Observaciones = observacion ?? Observaciones;

        if (valorAprobado.HasValue)
            ValorAprobado = valorAprobado;

        Historial.Add(new HistorialEstado(
            estadoAnterior,
            nuevoEstado,
            responsable,
            DateTime.UtcNow,
            observacion));

        UpdatedAt = DateTime.UtcNow;
    }
}
