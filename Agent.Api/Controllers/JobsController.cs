using Agent.Api.Models;
using Application.AccountPlanning.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agent.Api.Controllers
{
    /// <summary>
    /// Endpoint de polling para jobs de background.
    /// El frontend llama GET /api/jobs/{id}/status cada N segundos
    /// para saber si un job terminó.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/jobs")]
    public class JobsController : ControllerBase
    {
        private readonly IBackgroundJobService _jobService;
        private readonly ILogger<JobsController> _logger;

        public JobsController(IBackgroundJobService jobService, ILogger<JobsController> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        /// <summary>
        /// Polling endpoint — el más importante del MVP.
        /// Retorna el estado actual del job con progreso y paso actual.
        /// </summary>
        [HttpGet("{id:guid}/status")]
        [ProducesResponseType(typeof(JobStatusResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetStatus(Guid id, CancellationToken ct)
        {
            var job = await _jobService.GetStatusAsync(id, ct);
            if (job == null) return NotFound();

            return Ok(new JobStatusResponse
            {
                Id          = job.Id,
                JobType     = job.JobType.ToString(),
                Status      = job.Status.ToString(),
                Progress    = job.Progress,
                CurrentStep = job.CurrentStep,
                ErrorMessage = job.ErrorMessage,
                CreatedAt   = job.CreatedAt,
                StartedAt   = job.StartedAt,
                CompletedAt = job.CompletedAt
            });
        }

        /// <summary>
        /// Busca todos los jobs de una entidad (ej: todos los jobs de una PlanningSession).
        /// Útil para ver historial de reintentos.
        /// </summary>
        [HttpGet("by-reference/{referenceId:guid}")]
        [ProducesResponseType(typeof(List<JobStatusResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByReference(Guid referenceId, CancellationToken ct)
        {
            var jobs = await _jobService.GetByReferenceAsync(referenceId, ct);

            var response = jobs.Select(job => new JobStatusResponse
            {
                Id          = job.Id,
                JobType     = job.JobType.ToString(),
                Status      = job.Status.ToString(),
                Progress    = job.Progress,
                CurrentStep = job.CurrentStep,
                ErrorMessage = job.ErrorMessage,
                CreatedAt   = job.CreatedAt,
                StartedAt   = job.StartedAt,
                CompletedAt = job.CompletedAt
            }).ToList();

            return Ok(response);
        }
    }
}
