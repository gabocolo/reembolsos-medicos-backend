using Reembolsos.Domain.Exceptions;

namespace Reembolsos.Domain.ValueObjects;

/// <summary>
/// Value object que representa el diagnóstico médico asociado al reembolso.
/// Clasificación ADR-006: Sensible (PII-Salud) — NUNCA registrar en logs,
/// acceso altamente restringido, cifrado en reposo.
/// </summary>
public record Diagnostico
{
    /// <summary>
    /// Código CIE-10 del diagnóstico.
    /// Clasificación ADR-006: Sensible (PII-Salud) — [REDACTED] en logs.
    /// </summary>
    public string CodigoCIE10 { get; }

    /// <summary>
    /// Descripción del diagnóstico médico.
    /// Clasificación ADR-006: Sensible (PII-Salud) — [REDACTED] en logs.
    /// </summary>
    public string Descripcion { get; }

    public Diagnostico(string codigoCIE10, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(codigoCIE10))
            throw new DomainException("El código CIE-10 del diagnóstico no puede estar vacío.");

        if (string.IsNullOrWhiteSpace(descripcion))
            throw new DomainException("La descripción del diagnóstico no puede estar vacía.");

        CodigoCIE10 = codigoCIE10.Trim();
        Descripcion = descripcion.Trim();
    }
}
