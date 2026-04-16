namespace Reembolsos.Domain.Entities;

/// <summary>
/// Value object que representa la factura que soporta el cobro del servicio médico.
/// Inmutable por diseño (ADR-001 — regla de value objects).
/// RN-R12: campos de factura son inmutables después de radicados.
/// </summary>
public sealed record Factura(string NumeroFactura);
