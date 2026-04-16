namespace Reembolsos.Domain.Entities;

/// <summary>
/// Value object que representa el diagnóstico CIE-10 asociado al servicio médico.
/// Clasificación DLP: PII-Salud — nunca registrar en logs (ADR-006).
/// Inmutable por diseño (ADR-001).
/// </summary>
public sealed record Diagnostico(string CodigoCIE10, string Descripcion);
