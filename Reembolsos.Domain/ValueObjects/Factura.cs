using Reembolsos.Domain.Exceptions;

namespace Reembolsos.Domain.ValueObjects;

/// <summary>
/// Value object que representa la factura que soporta el cobro del servicio médico.
/// Clasificación ADR-006: Interno — uso interno, no exponer externamente.
/// Inmutable post-radicación (RN-R12): el agregado Reembolso es responsable de
/// rechazar cualquier intento de modificación después de la radicación.
/// </summary>
public record Factura
{
    /// <summary>Número único de la factura médica.</summary>
    public string NumeroFactura { get; }

    public Factura(string numeroFactura)
    {
        if (string.IsNullOrWhiteSpace(numeroFactura))
            throw new DomainException("El número de factura no puede ser nulo ni vacío.");

        NumeroFactura = numeroFactura.Trim();
    }
}
