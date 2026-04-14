namespace Domain.Entities
{
    /// <summary>
    /// Job genérico de background. Cualquier módulo puede encolar un job.
    /// El Worker lo toma con lock optimista y actualiza progreso.
    /// El frontend hace polling de GET /api/jobs/{id}/status.
    /// </summary>
    public class BackgroundJob
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Tipo de job — determina qué worker lo procesa.
        /// </summary>
        public BackgroundJobType JobType { get; set; }

        /// <summary>
        /// ID de la entidad relacionada (ej: PlanningSessionId).
        /// Permite al worker encontrar los datos que necesita.
        /// </summary>
        public Guid ReferenceId { get; set; }

        public BackgroundJobStatus Status { get; set; } = BackgroundJobStatus.Queued;

        /// <summary>
        /// Progreso 0-100. El worker lo actualiza periódicamente.
        /// </summary>
        public int Progress { get; set; }

        /// <summary>
        /// Descripción del paso actual para mostrar en el frontend.
        /// Ej: "Buscando información en LinkedIn", "Analizando resultados".
        /// </summary>
        public string? CurrentStep { get; set; }

        public string? ErrorMessage { get; set; }

        /// <summary>
        /// ID del worker que tomó el job (lock optimista).
        /// Null si está en cola.
        /// </summary>
        public string? LockedBy { get; set; }
        public DateTime? LockedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
