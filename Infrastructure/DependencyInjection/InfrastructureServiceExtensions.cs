using Application.AccountPlanning.Services;
using Application.Agents.AnalysisAgent;
using Application.Agents.ArchitectureAgent;
using Application.Agents.DeepResearchAgent;
using Application.Agents.IntentExtractionAgent;
using Application.Agents.PortfolioAgent;
using Application.Agents.ProjectManagerAgent;
using Application.Agents.QuickResearchAgent;
using Application.Agents.UnitTestAgent;
using Application.Orchestration;
using Application.Proposals;
using Application.Shared;
using Domain.Interfaces;
using Infrastructure.Adapters;
using Infrastructure.Logging;
using Infrastructure.Services;
using Infrastructure.Persistence;
using Infrastructure.Plugins;
using Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.DependencyInjection
{
    public static class InfrastructureServiceExtensions
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            InfrastructureConfig config,
            KnowledgeBaseConfig? knowledgeBaseConfig = null,
            WebSearchConfig? webSearchConfig = null)
        {
            // Config de Azure DevOps — compartida por los plugins
            var devOpsConfig = new AzureDevOpsConfig
            {
                OrganizationUrl = config.DevOpsOrganizationUrl,
                ProjectName = config.DevOpsProjectName,
                PersonalAccessToken = config.DevOpsPat
            };

            // Config del LLM
            var kernelConfig = new KernelConfig
            {
                ApiKey = config.OpenAiApiKey,
                DeploymentName = config.OpenAiModel   // ej: "gpt-4o"
            };

            // Plugins
            services.AddSingleton(devOpsConfig);
            services.AddSingleton<RepoReaderPlugin>();
            services.AddSingleton<DevOpsPlugin>();
            services.AddSingleton<CodeAnalyzerPlugin>();

            // Logger de decisiones
            services.AddSingleton<IDecisionLogger>(sp =>
                new SqlDecisionLogRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<SqlDecisionLogRepository>>()
                ));

            // Interfaces de dominio → implementaciones de infra
            services.AddSingleton<IRepoReader>(sp => sp.GetRequiredService<RepoReaderPlugin>());
            services.AddSingleton<IDevOpsWriter>(sp => sp.GetRequiredService<DevOpsPlugin>());

            // Kernel config
            services.AddSingleton(kernelConfig);
            
            // Dispatcher
            services.AddSingleton<CoreDispatcher>();

            // Repositorios de conversación y estimaciones
            services.AddSingleton<IConversationRepository>(sp =>
                new ConversationRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<ConversationRepository>>()
                ));

            services.AddSingleton<IEstimationRepository>(sp =>
                new EstimationRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<EstimationRepository>>()
                ));

            services.AddSingleton<IAgentOutputHandler, ProjectEstimationOutputHandler>();
            services.AddSingleton<IAgentOutputHandler, ArchitectureIterationOutputHandler>();

            // ConversationService genérico — recibe todos los handlers automáticamente
            services.AddSingleton<ConversationService>();

            // Repositorio de propuestas
            services.AddSingleton<IProposalRepository>(sp =>
                new ProposalRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<ProposalRepository>>()
                ));

            // Background Jobs — cola genérica con lock optimista
            services.AddSingleton<IBackgroundJobRepository>(sp =>
                new BackgroundJobRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<BackgroundJobRepository>>()
                ));
            services.AddSingleton<IBackgroundJobService, BackgroundJobService>();

            // Account Planning — Clientes
            services.AddSingleton<IClientRepository>(sp =>
                new ClientRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<ClientRepository>>()
                ));
            services.AddSingleton<IClientService, ClientService>();

            // Account Planning — Sesiones
            services.AddSingleton<IPlanningSessionRepository>(sp =>
                new PlanningSessionRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<PlanningSessionRepository>>()
                ));
            services.AddSingleton<IPlanningSessionService, PlanningSessionService>();

            // Account Planning — Research Results + Account Plans
            services.AddSingleton<IResearchResultRepository>(sp =>
                new ResearchResultRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<ResearchResultRepository>>()
                ));
            services.AddSingleton<IAccountPlanRepository>(sp =>
                new AccountPlanRepository(
                    config.SqlConnectionString,
                    sp.GetRequiredService<ILogger<AccountPlanRepository>>()
                ));

            // Extractor de métricas (fallback LLM para iteraciones sin métricas)
            services.AddSingleton<MetricsExtractor>();

            // Servicio de propuestas
            services.AddSingleton<IProposalService, ProposalService>();

            // Web Search — múltiples proveedores activos simultáneamente
            if (webSearchConfig?.Tavily is { ApiKey: { Length: > 0 } })
            {
                services.AddSingleton<IWebSearchAdapter>(sp =>
                    new TavilyWebSearchAdapter(
                        webSearchConfig.Tavily.ApiKey,
                        sp.GetRequiredService<ILogger<TavilyWebSearchAdapter>>()));
            }
            // OpenAI web search — reutiliza la API key del LLM si no se configura una propia
            var openAiSearchKey = webSearchConfig?.OpenAi?.ApiKey;
            if (string.IsNullOrWhiteSpace(openAiSearchKey)) openAiSearchKey = config.OpenAiApiKey;
            if (!string.IsNullOrWhiteSpace(openAiSearchKey))
            {
                var openAiModel = webSearchConfig?.OpenAi?.Model ?? "gpt-4o-mini";
                services.AddSingleton<IWebSearchAdapter>(sp =>
                    new OpenAiWebSearchAdapter(
                        openAiSearchKey,
                        sp.GetRequiredService<ILogger<OpenAiWebSearchAdapter>>(),
                        openAiModel));
            }
            // Futuro: if (webSearchConfig?.Bing != null) services.AddSingleton<IWebSearchAdapter>(new BingWebSearchAdapter(...));
            services.AddSingleton<IWebSearchService, WebSearchService>();

            // Knowledge Base (Qdrant RAG) — requerido por ArchitectureAgentRunner y ProjectManagerAgentRunner
            if (knowledgeBaseConfig != null)
                services.AddKnowledgeBase(knowledgeBaseConfig, config.OpenAiApiKey);
            else
                services.AddSingleton<IKnowledgeIngestionService, NullKnowledgeIngestionService>();

            // Agentes — registrados como IAgentRunner para que el Dispatcher los encuentre
            services.AddSingleton<IAgentRunner, UnitTestAgentRunner>();
            services.AddSingleton<IAgentRunner, ProjectManagerAgentRunner>();
            services.AddSingleton<IAgentRunner, ArchitectureAgentRunner>();
            services.AddSingleton<IAgentRunner, IntentExtractionAgentRunner>();
            services.AddSingleton<IAgentRunner, QuickResearchAgentRunner>();
            services.AddSingleton<IAgentRunner, DeepResearchAgentRunner>();
            services.AddSingleton<IAgentRunner, AnalysisAgentRunner>();
            services.AddSingleton<IAgentRunner, PortfolioAgentRunner>();

            return services;
        }
    }
}
