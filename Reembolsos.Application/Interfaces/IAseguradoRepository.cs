using Reembolsos.Domain.Entities;

namespace Reembolsos.Application.Interfaces;

/// <summary>
/// Puerto (port) de acceso a datos del agregado Asegurado.
/// Implementado en Infrastructure — ADR-001.
/// </summary>
public interface IAseguradoRepository
{
    /// <summary>
    /// Verifica si ya existe un asegurado con el documento indicado.
    /// Usado para garantizar unicidad (RN-A01).
    /// </summary>
    Task<bool> ExistsDocumentoAsync(string documento, CancellationToken ct = default);

    /// <summary>
    /// Verifica si ya existe una póliza con el número indicado.
    /// Usado para garantizar unicidad (RN-A02).
    /// </summary>
    Task<bool> ExistsNumeroPolizaAsync(string numeroPoliza, CancellationToken ct = default);

    /// <summary>
    /// Obtiene un asegurado por su documento de identidad.
    /// Retorna null si no existe.
    /// </summary>
    Task<Asegurado?> GetByDocumentoAsync(string documento, CancellationToken ct = default);

    /// <summary>
    /// Verifica si el asegurado tiene reembolsos en estado de tramitación activa.
    /// Usado para impedir cancelación de póliza (RN-A08).
    /// Estados en trámite: RADICADO, EN_REVISION_DOCUMENTAL, DEVUELTO_POR_DOCUMENTOS,
    /// EN_AUDITORIA_MEDICA, EN_VALIDACION_COBERTURA.
    /// </summary>
    Task<bool> HasReembolsosEnTramiteAsync(string documento, CancellationToken ct = default);

    /// <summary>
    /// Retorna el deducible consumido actual del asegurado para el año en curso.
    /// Usado en la validación RN-A04.
    /// </summary>
    Task<decimal> GetDeducibleConsumidoAsync(string documento, CancellationToken ct = default);

    /// <summary>
    /// Retorna el monto ya reembolsado en el año en curso.
    /// Usado en la validación RN-A05.
    /// </summary>
    Task<decimal> GetReembolsadoAnualAsync(string documento, CancellationToken ct = default);
}
