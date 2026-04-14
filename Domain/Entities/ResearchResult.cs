namespace Domain.Entities
{
    /// <summary>
    /// Hallazgo individual de investigación con source attribution obligatoria.
    /// Cada resultado tiene su fuente, URL y fecha — sin excepción.
    /// </summary>
    public class ResearchResult
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanningSessionId { get; set; }

        public ResearchSource Source { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public string SourceUrl { get; set; } = string.Empty;
        public DateTime? SourceDate { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Snippet { get; set; } = string.Empty;

        /// <summary>
        /// Score de relevancia (0.0 a 1.0). Asignado por el agente.
        /// </summary>
        public double Relevance { get; set; }

        /// <summary>
        /// Categoría del hallazgo: finanzas, tecnología, estrategia, etc.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
