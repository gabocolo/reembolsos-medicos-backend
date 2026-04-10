using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.AccountPlanning.Services
{
    public class PlanningSessionService : IPlanningSessionService
    {
        private readonly IPlanningSessionRepository _sessionRepo;
        private readonly IBackgroundJobService _jobService;
        private readonly ILogger<PlanningSessionService> _logger;

        public PlanningSessionService(
            IPlanningSessionRepository sessionRepo,
            IBackgroundJobService jobService,
            ILogger<PlanningSessionService> logger)
        {
            _sessionRepo = sessionRepo;
            _jobService = jobService;
            _logger = logger;
        }

        public Task<PlanningSession?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => _sessionRepo.GetByIdAsync(id, ct);

        public Task<List<PlanningSession>> GetByClientIdAsync(Guid clientId, CancellationToken ct = default)
            => _sessionRepo.GetByClientIdAsync(clientId, ct);

        public Task<List<PlanningSession>> GetByUserIdAsync(string userId, CancellationToken ct = default)
            => _sessionRepo.GetByUserIdAsync(userId, ct);

        // ─── CreateAsync ──────────────────────────────────────────────────────────

        public async Task<PlanningSession> CreateAsync(
            Guid clientId, string userId, string? language = null, CancellationToken ct = default)
        {
            var session = new PlanningSession
            {
                ClientId = clientId,
                Status = PlanningSessionStatus.Queued,
                CreatedByUserId = userId,
                Language = language ?? "es"
            };

            var created = await _sessionRepo.CreateAsync(session, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Sesión creada. Id={Id} ClientId={ClientId}",
                created.Id, clientId);

            return created;
        }

        // ─── StartQuickSearchAsync ────────────────────────────────────────────────

        public async Task<PlanningSession> StartQuickSearchAsync(
            Guid sessionId, string? userIntent = null, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.Queued,
                PlanningSessionStatus.QuickSearching);

            session.Status = PlanningSessionStatus.QuickSearching;
            if (!string.IsNullOrEmpty(userIntent))
                session.UserIntent = userIntent;

            await _sessionRepo.UpdateAsync(session, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Quick search iniciado. SessionId={Id}", sessionId);

            return session;
        }

        // ─── CompleteQuickSearchAsync ─────────────────────────────────────────────

        public async Task<PlanningSession> CompleteQuickSearchAsync(
            Guid sessionId, string quickSearchSummary, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.QuickSearching,
                PlanningSessionStatus.AwaitingConfirmation);

            session.Status = PlanningSessionStatus.AwaitingConfirmation;
            session.QuickSearchSummary = quickSearchSummary;
            await _sessionRepo.UpdateAsync(session, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Quick search completado. SessionId={Id}", sessionId);

            return session;
        }

        // ─── RejectQuickSearchAsync ───────────────────────────────────────────────

        public async Task<PlanningSession> RejectQuickSearchAsync(
            Guid sessionId, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            if (session.Status != PlanningSessionStatus.AwaitingConfirmation
                && session.Status != PlanningSessionStatus.QuickSearchDone)
                throw new InvalidOperationException(
                    $"Solo se puede rechazar en AwaitingConfirmation o QuickSearchDone. Estado actual: {session.Status}");

            session.Status = PlanningSessionStatus.Queued;
            session.QuickSearchSummary = null;
            await _sessionRepo.UpdateAsync(session, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Quick search rechazado. SessionId={Id}", sessionId);

            return session;
        }

        // ─── ConfirmClientAsync ───────────────────────────────────────────────────

        public async Task<(PlanningSession Session, BackgroundJob Job)> ConfirmClientAsync(
            Guid sessionId, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.AwaitingConfirmation,
                PlanningSessionStatus.DeepSearching);

            session.Status = PlanningSessionStatus.DeepSearching;
            await _sessionRepo.UpdateStatusAsync(sessionId, session.Status, ct);

            var job = await _jobService.EnqueueAsync(BackgroundJobType.DeepResearch, sessionId, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Cliente confirmado. SessionId={Id} JobId={JobId}",
                sessionId, job.Id);

            return (session, job);
        }

        // ─── SubmitLinkedInDataAsync ──────────────────────────────────────────────

        public async Task<PlanningSession> SubmitLinkedInDataAsync(
            Guid sessionId, string linkedInData, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.AwaitingLinkedInInput,
                PlanningSessionStatus.DeepSearching);

            session.LinkedInManualData = linkedInData;
            session.Status = PlanningSessionStatus.DeepSearching;
            await _sessionRepo.UpdateAsync(session, ct);

            _logger.LogInformation(
                "[PlanningSessionService] LinkedIn data recibida. SessionId={Id}", sessionId);

            return session;
        }

        // ─── SetFocusAsync ────────────────────────────────────────────────────────

        public async Task<(PlanningSession Session, BackgroundJob Job)> SetFocusAsync(
            Guid sessionId, string companyType, string contactRole, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.AwaitingFocus,
                PlanningSessionStatus.GeneratingPortfolio);

            session.FocusCompanyType = companyType;
            session.FocusContactRole = contactRole;
            session.Status = PlanningSessionStatus.GeneratingPortfolio;
            await _sessionRepo.UpdateAsync(session, ct);

            var job = await _jobService.EnqueueAsync(BackgroundJobType.PortfolioGeneration, sessionId, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Enfoque definido. SessionId={Id} JobId={JobId}",
                sessionId, job.Id);

            return (session, job);
        }

        // ─── ApproveAsync ─────────────────────────────────────────────────────────

        public async Task<PlanningSession> ApproveAsync(Guid sessionId, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.UnderRevision,
                PlanningSessionStatus.Approved);

            session.Status = PlanningSessionStatus.Approved;
            await _sessionRepo.UpdateStatusAsync(sessionId, session.Status, ct);

            _logger.LogInformation("[PlanningSessionService] Planning aprobado. SessionId={Id}", sessionId);

            return session;
        }

        // ─── RegeneratePortfolioAsync ─────────────────────────────────────────────

        public async Task<(PlanningSession Session, BackgroundJob Job)> RegeneratePortfolioAsync(
            Guid sessionId, string? language = null, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            ValidateTransition(session, PlanningSessionStatus.UnderRevision,
                PlanningSessionStatus.GeneratingPortfolio);

            if (!string.IsNullOrEmpty(language))
                session.Language = language;

            session.Status = PlanningSessionStatus.GeneratingPortfolio;
            await _sessionRepo.UpdateAsync(session, ct);

            var job = await _jobService.EnqueueAsync(BackgroundJobType.PortfolioGeneration, sessionId, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Regenerando portafolio. SessionId={Id} Language={Lang}",
                sessionId, session.Language);

            return (session, job);
        }

        // ─── RetryAsync ───────────────────────────────────────────────────────────

        public async Task<(PlanningSession Session, BackgroundJob Job)> RetryAsync(
            Guid sessionId, CancellationToken ct = default)
        {
            var session = await GetOrThrowAsync(sessionId, ct);

            if (session.Status != PlanningSessionStatus.Failed)
                throw new InvalidOperationException(
                    $"Solo se puede reintentar en estado Failed. Estado actual: {session.Status}");

            session.Status = PlanningSessionStatus.Queued;
            await _sessionRepo.UpdateStatusAsync(sessionId, session.Status, ct);

            // Reencolar como DeepResearch — es el job más común que falla
            var job = await _jobService.EnqueueAsync(BackgroundJobType.DeepResearch, sessionId, ct);

            _logger.LogInformation(
                "[PlanningSessionService] Reintento. SessionId={Id} JobId={JobId}",
                sessionId, job.Id);

            return (session, job);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private async Task<PlanningSession> GetOrThrowAsync(Guid id, CancellationToken ct)
        {
            return await _sessionRepo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Sesión no encontrada: {id}");
        }

        private static void ValidateTransition(
            PlanningSession session,
            PlanningSessionStatus expectedCurrent,
            PlanningSessionStatus target)
        {
            if (session.Status != expectedCurrent)
                throw new InvalidOperationException(
                    $"Transición inválida: {session.Status} → {target}. " +
                    $"Se esperaba estado {expectedCurrent}.");
        }
    }
}
