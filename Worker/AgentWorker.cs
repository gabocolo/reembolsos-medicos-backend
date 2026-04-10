using Application.AccountPlanning.Services;
using Application.Orchestration;
using Domain.Entities;
using Domain.Interfaces;
using Worker.Workers;

namespace Worker
{
    public class AgentWorker(
        CoreDispatcher dispatcher,
        IBackgroundJobRepository jobRepository,
        DeepResearchWorker deepResearchWorker,
        PortfolioGenerationWorker portfolioWorker,
        ILogger<AgentWorker> logger,
        IHostEnvironment env) : BackgroundService
    {
        private readonly CoreDispatcher _dispatcher = dispatcher;
        private readonly IBackgroundJobRepository _jobRepository = jobRepository;
        private readonly DeepResearchWorker _deepResearchWorker = deepResearchWorker;
        private readonly PortfolioGenerationWorker _portfolioWorker = portfolioWorker;
        private readonly ILogger<AgentWorker> _logger = logger;
        private readonly IHostEnvironment _env = env;

        private readonly string _workerId = $"worker-{Environment.MachineName}-{Environment.ProcessId}";

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation("AgentWorker iniciado. WorkerId={WorkerId} Mode={Mode}",
                _workerId, _env.IsDevelopment() ? "DESARROLLO" : "PRODUCCIÓN");

            // Ambos modos corren en paralelo en dev:
            // - Modo tabla: procesa BackgroundJobs de la BD
            // - Modo consola: acepta input directo (solo dev)
            var tasks = new List<Task> { RunTableModeAsync(ct) };

            if (_env.IsDevelopment())
                tasks.Add(RunConsoleModeAsync(ct));

            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Modo tabla: cada 5 segundos busca jobs en cola (BackgroundJobs con Status=Queued).
        /// Toma uno con lock optimista y lo procesa.
        /// </summary>
        private async Task RunTableModeAsync(CancellationToken ct)
        {
            _logger.LogInformation("[TableMode] Activo. Polling cada 5 segundos.");

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var job = await _jobRepository.TryDequeueAsync(_workerId, ct: ct);

                    if (job != null)
                    {
                        _logger.LogInformation(
                            "[TableMode] Job tomado. Id={Id} Type={Type} Ref={Ref}",
                            job.Id, job.JobType, job.ReferenceId);

                        await ProcessJobAsync(job, ct);
                    }
                    else
                    {
                        // No hay jobs — esperar antes de volver a consultar
                        await Task.Delay(TimeSpan.FromSeconds(5), ct);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[TableMode] Error en el loop de polling.");
                    await Task.Delay(TimeSpan.FromSeconds(10), ct);
                }
            }
        }

        /// <summary>
        /// Procesa un job según su tipo.
        /// Los workers específicos (DeepResearchWorker, etc.) se crean en SPEC_05+.
        /// Por ahora solo actualiza progreso y completa — placeholder para los workers reales.
        /// </summary>
        private async Task ProcessJobAsync(BackgroundJob job, CancellationToken ct)
        {
            try
            {
                switch (job.JobType)
                {
                    case BackgroundJobType.DeepResearch:
                        await _deepResearchWorker.ProcessAsync(job, ct);
                        break;

                    case BackgroundJobType.PortfolioGeneration:
                        await _portfolioWorker.ProcessAsync(job, ct);
                        break;

                    default:
                        _logger.LogWarning(
                            "[TableMode] Worker no implementado para {Type}. Job marcado como completado.",
                            job.JobType);
                        await _jobRepository.CompleteAsync(job.Id, ct);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "[TableMode] Error procesando job. Id={Id} Type={Type}",
                    job.Id, job.JobType);

                await _jobRepository.FailAsync(job.Id, ex.Message, ct);
            }
        }

        /// <summary>
        /// Modo desarrollo: acepta peticiones escritas en consola.
        /// Útil para probar el agente sin infraestructura de colas.
        /// </summary>
        private async Task RunConsoleModeAsync(CancellationToken ct)
        {
            _logger.LogInformation("[ConsoleMode] Activo. Escribe una petición y presiona Enter.");
            _logger.LogInformation("[ConsoleMode] Ejemplo: genera tests para OrderService.cs en repo mi-repo");

            while (!ct.IsCancellationRequested)
            {
                Console.Write("\n> ");
                var input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input)) continue;
                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

                var request = BuildTestRequest(input);

                _logger.LogInformation("[ConsoleMode] Procesando RequestId={Id}", request.RequestId);

                var result = await _dispatcher.DispatchAsync(request, ct);

                if (result.Success)
                {
                    _logger.LogInformation("Completado: {Summary}", result.Summary);
                    foreach (var artifact in result.Artifacts)
                        _logger.LogInformation("  -> {Label}: {Value}", artifact.Label, artifact.Value);
                }
                else
                {
                    _logger.LogError("Fallo: {Summary} | {Error}", result.Summary, result.ErrorDetail);
                }
            }
        }

        private static AgentRequest BuildTestRequest(string consoleInput)
        {
            var parts = consoleInput.Split(' ');
            var className = parts.Length > 3 ? parts[3].Replace(".cs", "") : "MiClase";
            var repoName = parts.Length > 6 ? parts[6] : "mi-repo";

            return new AgentRequest
            {
                UserMessage = consoleInput,
                TargetAgent = AgentType.UnitTestAgent,
                Channel = RequestChannel.WebPortal,
                UserName = "dev-local",
                Metadata = new Dictionary<string, string>
                {
                    ["repoName"] = repoName,
                    ["projectName"] = "MiProyecto",
                    ["targetFilePath"] = $"src/Services/{className}.cs",
                    ["targetClassName"] = className
                }
            };
        }
    }
}
