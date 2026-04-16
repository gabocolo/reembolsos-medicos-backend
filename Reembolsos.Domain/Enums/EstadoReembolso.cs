namespace Reembolsos.Domain.Enums;

/// <summary>
/// Estados del ciclo de vida de un reembolso médico.
/// Transiciones permitidas definidas en L1 sección 4.1.
/// </summary>
public enum EstadoReembolso
{
    RADICADO,
    EN_REVISION_DOCUMENTAL,
    DEVUELTO_POR_DOCUMENTOS,
    EN_AUDITORIA_MEDICA,
    RECHAZADO_MEDICO,
    EN_VALIDACION_COBERTURA,
    RECHAZADO_COBERTURA,
    APROBADO,
    PAGADO
}
