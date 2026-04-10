using Application.Orchestration;
using Domain.Entities;
using Domain.Interfaces;

namespace Worker.Workers
{
    /// <summary>
    /// Procesa jobs de generación de portafolio.
    /// Ejecuta PortfolioAgent con los resultados previos y guarda el AccountPlan.
    /// </summary>
    public class PortfolioGenerationWorker
    {
        private readonly CoreDispatcher _dispatcher;
        private readonly IBackgroundJobRepository _jobRepo;
        private readonly IPlanningSessionRepository _sessionRepo;
        private readonly IResearchResultRepository _resultRepo;
        private readonly IAccountPlanRepository _planRepo;
        private readonly IClientRepository _clientRepo;
        private readonly ILogger<PortfolioGenerationWorker> _logger;

        public PortfolioGenerationWorker(
            CoreDispatcher dispatcher,
            IBackgroundJobRepository jobRepo,
            IPlanningSessionRepository sessionRepo,
            IResearchResultRepository resultRepo,
            IAccountPlanRepository planRepo,
            IClientRepository clientRepo,
            ILogger<PortfolioGenerationWorker> logger)
        {
            _dispatcher = dispatcher;
            _jobRepo = jobRepo;
            _sessionRepo = sessionRepo;
            _resultRepo = resultRepo;
            _planRepo = planRepo;
            _clientRepo = clientRepo;
            _logger = logger;
        }

        public async Task ProcessAsync(BackgroundJob job, CancellationToken ct)
        {
            var sessionId = job.ReferenceId;

            var session = await _sessionRepo.GetByIdAsync(sessionId, ct)
                ?? throw new InvalidOperationException($"Sesión no encontrada: {sessionId}");

            var client = await _clientRepo.GetByIdAsync(session.ClientId, ct)
                ?? throw new InvalidOperationException($"Cliente no encontrado: {session.ClientId}");

            await _jobRepo.UpdateProgressAsync(job.Id, 10, "Cargando resultados de investigación...", ct);

            // 1. Cargar resultados de investigación previos
            var results = await _resultRepo.GetBySessionIdAsync(sessionId, ct);

            var analysisContent = results
                .FirstOrDefault(r => r.Category == "analysis")?.Snippet ?? "";

            var researchContent = results
                .FirstOrDefault(r => r.Category == "deep-research")?.Snippet ?? "";

            var combinedResults = string.IsNullOrEmpty(analysisContent)
                ? researchContent
                : analysisContent;

            await _jobRepo.UpdateProgressAsync(job.Id, 30, "Generando portafolio personalizado...", ct);

            // 2. Ejecutar PortfolioAgent
            var portfolioRequest = new AgentRequest
            {
                UserMessage = "Genera el documento de portafolio personalizado",
                TargetAgent = AgentType.PortfolioAgent,
                Channel = RequestChannel.WebPortal,
                UserName = session.CreatedByUserId,
                Metadata = new Dictionary<string, string>
                {
                    ["analysisResults"] = combinedResults,
                    ["clientName"] = client.Name,
                    ["clientIndustry"] = client.Industry,
                    ["clientCountry"] = client.Country,
                    ["focusCompanyType"] = session.FocusCompanyType ?? "No especificado",
                    ["focusContactRole"] = session.FocusContactRole ?? "No especificado",
                    ["language"] = session.Language
                }
            };

            var portfolioResult = await _dispatcher.DispatchAsync(portfolioRequest, ct);

            if (!portfolioResult.Success)
            {
                await _jobRepo.FailAsync(job.Id, $"PortfolioAgent falló: {portfolioResult.ErrorDetail}", ct);
                await _sessionRepo.UpdateStatusAsync(sessionId, PlanningSessionStatus.Failed, ct);
                return;
            }

            await _jobRepo.UpdateProgressAsync(job.Id, 80, "Guardando portafolio...", ct);

            // 3. Guardar el AccountPlan
            var plan = new AccountPlan
            {
                PlanningSessionId = sessionId,
                Language = session.Language,
                Content = portfolioResult.Summary
            };
            await _planRepo.CreateAsync(plan, ct);

            // 4. Actualizar sesión a UnderRevision
            await _sessionRepo.UpdateStatusAsync(sessionId, PlanningSessionStatus.UnderRevision, ct);
            await _jobRepo.CompleteAsync(job.Id, ct);

            _logger.LogInformation(
                "[PortfolioWorker] Portafolio generado. SessionId={Id} PlanVersion={V}",
                sessionId, plan.Version);
        }
    }
}
