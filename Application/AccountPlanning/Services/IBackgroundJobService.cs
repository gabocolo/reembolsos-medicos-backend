using Domain.Entities;

namespace Application.AccountPlanning.Services
{
    public interface IBackgroundJobService
    {
        /// <summary>
        /// Encola un nuevo job de background. Retorna el job con Id asignado.
        /// </summary>
        Task<BackgroundJob> EnqueueAsync(BackgroundJobType jobType, Guid referenceId, CancellationToken ct = default);

        /// <summary>
        /// Consulta el estado de un job (para polling desde el frontend).
        /// </summary>
        Task<BackgroundJob?> GetStatusAsync(Guid jobId, CancellationToken ct = default);

        /// <summary>
        /// Busca todos los jobs asociados a una entidad (ej: PlanningSession).
        /// </summary>
        Task<List<BackgroundJob>> GetByReferenceAsync(Guid referenceId, CancellationToken ct = default);
    }
}
