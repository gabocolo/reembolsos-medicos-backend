namespace Reembolsos.Domain.Enums;

/// <summary>
/// Género del asegurado.
/// Clasificación ADR-006: Sensible (PII) — no registrar en logs.
/// </summary>
public enum Genero
{
    MASCULINO,
    FEMENINO,
    OTRO
}
