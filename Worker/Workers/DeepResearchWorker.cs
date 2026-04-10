using Application.Orchestration;
using Domain.Entities;
using Domain.Interfaces;

namespace Worker.Workers
{
    /// <summary>
    /// Procesa jobs de DeepResearch.
    /// Pipeline: DeepResearchAgent → guarda resultados → AnalysisAgent → actualiza sesión.
    /// </summary>
    public class DeepResearchWorker
    {
        private readonly CoreDispatcher _dispatcher;
        private readonly IBackgroundJobRepository _jobRepo;
        private readonly IPlanningSessionRepository _sessionRepo;
        private readonly IResearchResultRepository _resultRepo;
        private readonly IClientRepository _clientRepo;
        private readonly ILogger<DeepResearchWorker> _logger;

        public DeepResearchWorker(
            CoreDispatcher dispatcher,
            IBackgroundJobRepository jobRepo,
            IPlanningSessionRepository sessionRepo,
            IResearchResultRepository resultRepo,
            IClientRepository clientRepo,
            ILogger<DeepResearchWorker> logger)
        {
            _dispatcher = dispatcher;
            _jobRepo = jobRepo;
            _sessionRepo = sessionRepo;
            _resultRepo = resultRepo;
            _clientRepo = clientRepo;
            _logger = logger;
        }

        public async Task ProcessAsync(BackgroundJob job, CancellationToken ct)
        {
            var sessionId = job.ReferenceId;

            // 1. Cargar datos de sesión y cliente
            var session = await _sessionRepo.GetByIdAsync(sessionId, ct)
                ?? throw new InvalidOperationException($"Sesión no encontrada: {sessionId}");

            var client = await _clientRepo.GetByIdAsync(session.ClientId, ct)
                ?? throw new InvalidOperationException($"Cliente no encontrado: {session.ClientId}");

            await _jobRepo.UpdateProgressAsync(job.Id, 10, "Preparando investigación profunda...", ct);

            // 2. Ejecutar DeepResearchAgent
            await _jobRepo.UpdateProgressAsync(job.Id, 20, "Ejecutando investigación profunda...", ct);

            var deepRequest = new AgentRequest
            {
                UserMessage = $"Investiga profundamente a la empresa {client.Name}",
                TargetAgent = AgentType.DeepResearchAgent,
                Channel = RequestChannel.WebPortal,
                UserName = session.CreatedByUserId,
                Metadata = new Dictionary<string, string>
                {
                    ["clientName"] = client.Name,
                    ["clientIndustry"] = client.Industry,
                    ["clientCountry"] = client.Country,
                    ["clientWebsite"] = client.Website ?? "",
                    ["linkedInData"] = session.LinkedInManualData ?? "",
                    ["language"] = session.Language
                }
            };

            var deepResult = await _dispatcher.DispatchAsync(deepRequest, ct);

            if (!deepResult.Success)
            {
                await _jobRepo.FailAsync(job.Id, $"DeepResearchAgent falló: {deepResult.ErrorDetail}", ct);
                await _sessionRepo.UpdateStatusAsync(sessionId, PlanningSessionStatus.Failed, ct);
                return;
            }

            await _jobRepo.UpdateProgressAsync(job.Id, 50, "Investigación completa. Guardando resultados...", ct);

            // 3. Guardar resultado como ResearchResult (el contenido completo del agente)
            var researchResult = new ResearchResult
            {
                PlanningSessionId = sessionId,
                Source = ResearchSource.Web,
                SourceName = "DeepResearchAgent",
                SourceUrl = "internal://deep-research",
                Title = $"Investigación profunda — {client.Name}",
                Snippet = deepResult.Summary,
                Relevance = 1.0,
                Category = "deep-research"
            };
            await _resultRepo.CreateAsync(researchResult, ct);

            // 4. Ejecutar AnalysisAgent
            await _jobRepo.UpdateProgressAsync(job.Id, 65, "Analizando hallazgos y generando insights...", ct);

            var analysisRequest = new AgentRequest
            {
                UserMessage = "Genera el análisis estratégico",
                TargetAgent = AgentType.AnalysisAgent,
                Channel = RequestChannel.WebPortal,
                UserName = session.CreatedByUserId,
                Metadata = new Dictionary<string, string>
                {
                    ["researchResults"] = deepResult.Summary,
                    ["clientName"] = client.Name,
                    ["clientIndustry"] = client.Industry,
                    ["clientCountry"] = client.Country,
                    ["language"] = session.Language
                }
            };

            var analysisResult = await _dispatcher.DispatchAsync(analysisRequest, ct);

            if (!analysisResult.Success)
            {
                _logger.LogWarning(
                    "[DeepResearchWorker] AnalysisAgent falló pero DeepResearch fue exitoso. " +
                    "Continuando sin análisis. SessionId={Id}", sessionId);
            }
            else
            {
                // Guardar análisis como resultado adicional
                var analysisResearchResult = new ResearchResult
                {
                    PlanningSessionId = sessionId,
                    Source = ResearchSource.Web,
                    SourceName = "AnalysisAgent",
                    SourceUrl = "internal://analysis",
                    Title = $"Análisis estratégico — {client.Name}",
                    Snippet = analysisResult.Summary,
                    Relevance = 1.0,
                    Category = "analysis"
                };
                await _resultRepo.CreateAsync(analysisResearchResult, ct);
            }

            // 5. Actualizar sesión a AwaitingReview
            await _jobRepo.UpdateProgressAsync(job.Id, 90, "Finalizando...", ct);
            await _sessionRepo.UpdateStatusAsync(sessionId, PlanningSessionStatus.AwaitingReview, ct);
            await _jobRepo.CompleteAsync(job.Id, ct);

            _logger.LogInformation(
                "[DeepResearchWorker] Pipeline completada. SessionId={Id}", sessionId);
        }
    }
}
