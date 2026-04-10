using System.ComponentModel.DataAnnotations;

namespace Agent.Api.Models
{
    public class CreatePlanningSessionRequest
    {
        [Required]
        public Guid ClientId { get; set; }

        [MaxLength(10)]
        public string? Language { get; set; }
    }

    public class StartQuickSearchRequest
    {
        public string? UserIntent { get; set; }
    }

    public class CompleteQuickSearchRequest
    {
        [Required]
        public string QuickSearchSummary { get; set; } = string.Empty;
    }

    public class ConfirmClientRequest
    {
        // Sin campos adicionales — la confirmación es explícita por endpoint
    }

    public class SubmitLinkedInRequest
    {
        [Required]
        public string LinkedInData { get; set; } = string.Empty;
    }

    public class SetFocusRequest
    {
        [Required, MaxLength(100)]
        public string CompanyType { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string ContactRole { get; set; } = string.Empty;
    }

    public class RegeneratePortfolioRequest
    {
        [MaxLength(10)]
        public string? Language { get; set; }
    }

    public class PlanningSessionResponse
    {
        public Guid Id { get; set; }
        public Guid ClientId { get; set; }
        public string Status { get; set; } = string.Empty;
        public Guid ConversationSessionId { get; set; }
        public string? UserIntent { get; set; }
        public string? QuickSearchSummary { get; set; }
        public string? FocusCompanyType { get; set; }
        public string? FocusContactRole { get; set; }
        public string Language { get; set; } = "es";
        public bool HasLinkedInData { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PlanningSessionWithJobResponse
    {
        public PlanningSessionResponse Session { get; set; } = null!;
        public Guid JobId { get; set; }
    }

    public class ResearchResultResponse
    {
        public Guid Id { get; set; }
        public string Source { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public string SourceUrl { get; set; } = string.Empty;
        public DateTime? SourceDate { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Snippet { get; set; } = string.Empty;
        public double Relevance { get; set; }
        public string Category { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
