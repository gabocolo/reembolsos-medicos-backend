using Agent.Api.Models;
using Application.AccountPlanning.Services;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agent.Api.Controllers
{
    /// <summary>
    /// Flujo de Account Planning sessions.
    /// Cada endpoint representa una acción del comercial en el flujo.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/planning-sessions")]
    public class PlanningSessionsController : ControllerBase
    {
        private readonly IPlanningSessionService _sessionService;
        private readonly IResearchResultRepository _resultRepo;
        private readonly ILogger<PlanningSessionsController> _logger;

        public PlanningSessionsController(
            IPlanningSessionService sessionService,
            IResearchResultRepository resultRepo,
            ILogger<PlanningSessionsController> logger)
        {
            _sessionService = sessionService;
            _resultRepo = resultRepo;
            _logger = logger;
        }

        // ─── GET /api/planning-sessions/{id} ──────────────────────────────────────

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var session = await _sessionService.GetByIdAsync(id, ct);
            if (session == null) return NotFound();
            return Ok(ToResponse(session));
        }

        // ─── GET /api/planning-sessions/by-client/{clientId} ──────────────────────

        [HttpGet("by-client/{clientId:guid}")]
        [ProducesResponseType(typeof(List<PlanningSessionResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByClient(Guid clientId, CancellationToken ct)
        {
            var sessions = await _sessionService.GetByClientIdAsync(clientId, ct);
            return Ok(sessions.Select(ToResponse));
        }

        // ─── GET /api/planning-sessions/my ────────────────────────────────────────

        [HttpGet("my")]
        [ProducesResponseType(typeof(List<PlanningSessionResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMy(CancellationToken ct)
        {
            // TODO: extraer userId del JWT cuando auth esté implementada
            var userId = "mock-user";
            var sessions = await _sessionService.GetByUserIdAsync(userId, ct);
            return Ok(sessions.Select(ToResponse));
        }

        // ─── POST /api/planning-sessions ──────────────────────────────────────────

        [HttpPost]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreatePlanningSessionRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = "mock-user";
            var session = await _sessionService.CreateAsync(request.ClientId, userId, request.Language, ct);

            return CreatedAtAction(nameof(GetById), new { id = session.Id }, ToResponse(session));
        }

        // ─── POST /api/planning-sessions/{id}/start-quick-search ──────────────────

        [HttpPost("{id:guid}/start-quick-search")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> StartQuickSearch(
            Guid id, [FromBody] StartQuickSearchRequest? request, CancellationToken ct)
        {
            try
            {
                var session = await _sessionService.StartQuickSearchAsync(id, request?.UserIntent, ct);
                return Ok(ToResponse(session));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/complete-quick-search ──────────────

        [HttpPost("{id:guid}/complete-quick-search")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CompleteQuickSearch(
            Guid id, [FromBody] CompleteQuickSearchRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var session = await _sessionService.CompleteQuickSearchAsync(
                    id, request.QuickSearchSummary, ct);
                return Ok(ToResponse(session));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/reject-quick-search ─────────────────

        [HttpPost("{id:guid}/reject-quick-search")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RejectQuickSearch(Guid id, CancellationToken ct)
        {
            try
            {
                var session = await _sessionService.RejectQuickSearchAsync(id, ct);
                return Ok(ToResponse(session));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/confirm ─────────────────────────────

        [HttpPost("{id:guid}/confirm")]
        [ProducesResponseType(typeof(PlanningSessionWithJobResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ConfirmClient(Guid id, CancellationToken ct)
        {
            try
            {
                var (session, job) = await _sessionService.ConfirmClientAsync(id, ct);
                return Ok(new PlanningSessionWithJobResponse
                {
                    Session = ToResponse(session),
                    JobId = job.Id
                });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/linkedin ────────────────────────────

        [HttpPost("{id:guid}/linkedin")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SubmitLinkedIn(
            Guid id, [FromBody] SubmitLinkedInRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var session = await _sessionService.SubmitLinkedInDataAsync(id, request.LinkedInData, ct);
                return Ok(ToResponse(session));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/focus ───────────────────────────────

        [HttpPost("{id:guid}/focus")]
        [ProducesResponseType(typeof(PlanningSessionWithJobResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetFocus(
            Guid id, [FromBody] SetFocusRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var (session, job) = await _sessionService.SetFocusAsync(
                    id, request.CompanyType, request.ContactRole, ct);

                return Ok(new PlanningSessionWithJobResponse
                {
                    Session = ToResponse(session),
                    JobId = job.Id
                });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/approve ─────────────────────────────

        [HttpPost("{id:guid}/approve")]
        [ProducesResponseType(typeof(PlanningSessionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
        {
            try
            {
                var session = await _sessionService.ApproveAsync(id, ct);
                return Ok(ToResponse(session));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/regenerate ──────────────────────────

        [HttpPost("{id:guid}/regenerate")]
        [ProducesResponseType(typeof(PlanningSessionWithJobResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Regenerate(
            Guid id, [FromBody] RegeneratePortfolioRequest request, CancellationToken ct)
        {
            try
            {
                var (session, job) = await _sessionService.RegeneratePortfolioAsync(
                    id, request.Language, ct);

                return Ok(new PlanningSessionWithJobResponse
                {
                    Session = ToResponse(session),
                    JobId = job.Id
                });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── POST /api/planning-sessions/{id}/retry ───────────────────────────────

        [HttpPost("{id:guid}/retry")]
        [ProducesResponseType(typeof(PlanningSessionWithJobResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Retry(Guid id, CancellationToken ct)
        {
            try
            {
                var (session, job) = await _sessionService.RetryAsync(id, ct);
                return Ok(new PlanningSessionWithJobResponse
                {
                    Session = ToResponse(session),
                    JobId = job.Id
                });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }

        // ─── GET /api/planning-sessions/{id}/results ──────────────────────────────

        [HttpGet("{id:guid}/results")]
        [ProducesResponseType(typeof(List<ResearchResultResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetResults(Guid id, CancellationToken ct)
        {
            var session = await _sessionService.GetByIdAsync(id, ct);
            if (session == null) return NotFound();

            var results = await _resultRepo.GetBySessionIdAsync(id, ct);
            return Ok(results.Select(r => new ResearchResultResponse
            {
                Id = r.Id,
                Source = r.Source.ToString(),
                SourceName = r.SourceName,
                SourceUrl = r.SourceUrl,
                SourceDate = r.SourceDate,
                Title = r.Title,
                Snippet = r.Snippet,
                Relevance = r.Relevance,
                Category = r.Category,
                CreatedAt = r.CreatedAt
            }));
        }

        // ─── Mapper ───────────────────────────────────────────────────────────────

        private static PlanningSessionResponse ToResponse(PlanningSession s) => new()
        {
            Id                    = s.Id,
            ClientId              = s.ClientId,
            Status                = s.Status.ToString(),
            ConversationSessionId = s.ConversationSessionId,
            UserIntent            = s.UserIntent,
            QuickSearchSummary    = s.QuickSearchSummary,
            FocusCompanyType      = s.FocusCompanyType,
            FocusContactRole      = s.FocusContactRole,
            Language              = s.Language,
            HasLinkedInData       = !string.IsNullOrEmpty(s.LinkedInManualData),
            CreatedByUserId       = s.CreatedByUserId,
            CreatedAt             = s.CreatedAt,
            UpdatedAt             = s.UpdatedAt
        };
    }
}
