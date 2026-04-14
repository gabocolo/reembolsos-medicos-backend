using System.ComponentModel.DataAnnotations;

namespace Agent.Api.Models
{
    public class CreateClientRequest
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Industry { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Country { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Website { get; set; }

        public string? Description { get; set; }

        [MaxLength(500)]
        public string? LinkedInUrl { get; set; }
    }

    public class UpdateClientRequest
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Industry { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Country { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Website { get; set; }

        public string? Description { get; set; }

        [MaxLength(500)]
        public string? LinkedInUrl { get; set; }
    }

    public class ClientResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string? Website { get; set; }
        public string? Description { get; set; }
        public string? LinkedInUrl { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
