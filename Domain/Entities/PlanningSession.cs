namespace Domain.Entities
{
    /// <summary>
    /// Sesión de Account Planning.
    /// Representa el flujo completo desde la intención del comercial
    /// hasta el portafolio aprobado. Tiene 12 estados posibles.
    /// </summary>
    public class PlanningSession
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ClientId { get; set; }
        public PlanningSessionStatus Status { get; set; } = PlanningSessionStatus.Queued;

        /// <summary>
        /// SessionId compartido con los agentes conversacionales
        /// (IntentExtraction, QuickResearch) para el historial de chat.
        /// </summary>
        public Guid ConversationSessionId { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Texto original del comercial describiendo la necesidad.
        /// </summary>
        public string? UserIntent { get; set; }

        /// <summary>
        /// Resumen generado por QuickResearchAgent para confirmación.
        /// </summary>
        public string? QuickSearchSummary { get; set; }

        /// <summary>
        /// Enfoque seleccionado por el comercial para la generación del portafolio.
        /// </summary>
        public string? FocusCompanyType { get; set; }
        public string? FocusContactRole { get; set; }

        /// <summary>
        /// Idioma target para la generación de contenido.
        /// Default: "es". El comercial puede cambiarlo.
        /// </summary>
        public string Language { get; set; } = "es";

        /// <summary>
        /// Datos de LinkedIn pegados manualmente (fallback).
        /// </summary>
        public string? LinkedInManualData { get; set; }

        public string CreatedByUserId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
