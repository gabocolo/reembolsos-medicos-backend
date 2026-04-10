namespace Domain.Entities
{
    /// <summary>
    /// Documento final del portafolio generado por PortfolioAgent.
    /// Puede haber varias versiones si el comercial regenera con otro idioma o enfoque.
    /// </summary>
    public class AccountPlan
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanningSessionId { get; set; }

        /// <summary>
        /// Número de versión (incrementa con cada regeneración).
        /// </summary>
        public int Version { get; set; } = 1;

        /// <summary>
        /// Idioma en que fue generado.
        /// </summary>
        public string Language { get; set; } = "es";

        /// <summary>
        /// Documento completo en markdown.
        /// Renderizado por ngx-markdown en el frontend.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
