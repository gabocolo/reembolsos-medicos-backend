using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IBackgroundJobRepository
    {
        Task<BackgroundJob?> GetByIdAsync(Guid id, CancellationToken ct = default);

        /// <summary>
        /// Busca jobs por referencia (ej: todos los jobs de una PlanningSession).
        /// </summary>
        Task<List<BackgroundJob>> GetByReferenceIdAsync(Guid referenceId, CancellationToken ct = default);

        Task<BackgroundJob> CreateAsync(BackgroundJob job, CancellationToken ct = default);

        /// <summary>
        /// Lock optimista: toma el siguiente job en cola.
        /// UPDATE ... SET Status=Running, LockedBy=@workerId WHERE Status=Queued AND LockedBy IS NULL
        /// Retorna null si no hay jobs disponibles.
        /// </summary>
        Task<BackgroundJob?> TryDequeueAsync(string workerId, BackgroundJobType? jobType = null, CancellationToken ct = default);

        /// <summary>
        /// Actualiza progreso y paso actual de un job en ejecución.
        /// </summary>
        Task UpdateProgressAsync(Guid id, int progress, string currentStep, CancellationToken ct = default);

        /// <summary>
        /// Marca un job como completado.
        /// </summary>
        Task CompleteAsync(Guid id, CancellationToken ct = default);

        /// <summary>
        /// Marca un job como fallido con mensaje de error.
        /// </summary>
        Task FailAsync(Guid id, string errorMessage, CancellationToken ct = default);
    }
}
