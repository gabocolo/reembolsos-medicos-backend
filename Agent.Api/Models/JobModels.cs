namespace Agent.Api.Models
{
    /// <summary>
    /// Response del endpoint de polling GET /api/jobs/{id}/status.
    /// El frontend consume esto cada N segundos.
    /// </summary>
    public class JobStatusResponse
    {
        public Guid Id { get; set; }
        public string JobType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Progress { get; set; }
        public string? CurrentStep { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
