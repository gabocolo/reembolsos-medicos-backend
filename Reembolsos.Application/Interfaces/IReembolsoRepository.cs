using Reembolsos.Domain.Entities;
using Reembolsos.Domain.Enums;

namespace Reembolsos.Application.Interfaces;

/// <summary>
/// Puerto (port) de acceso a datos del agregado Reembolso.
/// Implementado en Infrastructure — ADR-001.
/// </summary>
public interface IReembolsoRepository
{
    /// <summary>
    /// Verifica si ya existe un reembolso con el número de factura indicado.
    /// Garantiza idempotencia en la radicación (RN-R04).
    /// </summary>
    Task<bool> ExistsNumeroFacturaAsync(string numeroFactura, CancellationToken ct = default);

    /// <summary>
    /// Obtiene un reembolso por su identificador único.
    /// Retorna null si no existe.
    /// </summary>
    Task<Reembolso?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Retorna el estado actual de un reembolso sin cargar toda la entidad.
    /// Usado en la validación de transiciones (RN-R08).
    /// Retorna null si el reembolso no existe.
    /// </summary>
    Task<EstadoReembolso?> GetEstadoActualAsync(Guid id, CancellationToken ct = default);
}
