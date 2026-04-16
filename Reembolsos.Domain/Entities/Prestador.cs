namespace Reembolsos.Domain.Entities;

/// <summary>
/// Value object que representa la entidad de salud que prestó el servicio.
/// Inmutable por diseño (ADR-001).
/// </summary>
public sealed record Prestador(string Nit, string Nombre);
