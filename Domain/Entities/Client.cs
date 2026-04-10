namespace Domain.Entities
{
    /// <summary>
    /// Cliente (empresa) que el comercial quiere analizar.
    /// CRUD básico — los datos se enriquecen durante el planning.
    /// </summary>
    public class Client
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string? Website { get; set; }
        public string? Description { get; set; }
        public string? LinkedInUrl { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
