namespace Reembolsos.Domain.Enums;

/// <summary>
/// Estado del reembolso médico. Define el flujo completo del proceso.
/// Clasificación ADR-006: Interno — uso interno.
///
/// Estados terminales (no admiten más transiciones):
///   - RECHAZADO_MEDICO
///   - RECHAZADO_COBERTURA
///   - PAGADO
/// </summary>
public enum EstadoReembolso
{
    RADICADO,
    EN_REVISION_DOCUMENTAL,
    DEVUELTO_POR_DOCUMENTOS,
    EN_AUDITORIA_MEDICA,
    RECHAZADO_MEDICO,           // Estado terminal
    EN_VALIDACION_COBERTURA,
    RECHAZADO_COBERTURA,        // Estado terminal
    APROBADO,
    PAGADO                      // Estado terminal
}
