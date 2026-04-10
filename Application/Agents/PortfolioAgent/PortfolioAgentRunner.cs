using Application.Shared;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Reflection;

namespace Application.Agents.PortfolioAgent
{
    /// <summary>
    /// Agente batch que genera el documento final de portafolio personalizado.
    /// Se ejecuta desde el Worker cuando el comercial define el enfoque.
    /// </summary>
    public class PortfolioAgentRunner : BaseAgentRunner
    {
        public override AgentType AgentType => AgentType.PortfolioAgent;

        private readonly KernelConfig _kernelConfig;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IKnowledgeIngestionService _knowledgeService;

        public PortfolioAgentRunner(
            KernelConfig kernelConfig,
            ILoggerFactory loggerFactory,
            IDecisionLogger decisionLogger,
            IKnowledgeIngestionService knowledgeService)
            : base(decisionLogger, loggerFactory.CreateLogger<PortfolioAgentRunner>())
        {
            _kernelConfig = kernelConfig;
            _loggerFactory = loggerFactory;
            _knowledgeService = knowledgeService;
        }

        protected override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct)
        {
            // Pre-retrieval RAG: buscar casos de éxito relevantes
            var ragContext = await FetchRagContextAsync(request, ct);

            var systemPrompt = BuildSystemPrompt(request, ragContext);

            var kernel = KernelFactory.Create(_kernelConfig, _loggerFactory);
            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            var chatHistory = new ChatHistory(systemPrompt);
            chatHistory.AddUserMessage(
                "Genera el documento de portafolio personalizado para este cliente.");

            var response = await chatService.GetChatMessageContentAsync(
                chatHistory,
                new Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings
                {
                    Temperature = 0.5,
                    MaxTokens = 6000
                },
                kernel,
                ct);

            var content = response.Content ?? string.Empty;

            return AgentResult.Ok(request.RequestId, content, new List<AgentArtifact>
            {
                new()
                {
                    Type = "Portfolio",
                    Label = "Portafolio generado",
                    Value = request.Metadata.GetValueOrDefault("clientName", "unknown")
                }
            });
        }

        private async Task<string> FetchRagContextAsync(AgentRequest request, CancellationToken ct)
        {
            var clientName = request.Metadata.GetValueOrDefault("clientName", "");
            var clientIndustry = request.Metadata.GetValueOrDefault("clientIndustry", "");

            var query = $"casos de éxito servicios tecnología sector {clientIndustry} empresa {clientName}";
            var result = await _knowledgeService.SearchAsync(query, topK: 5, ct: ct);

            if (!result.Items.Any())
                return "No se encontraron casos de éxito relevantes en el RAG interno.";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== CASOS DE ÉXITO Y SERVICIOS DE TECH AND SOLVE ===");
            foreach (var item in result.Items)
            {
                sb.AppendLine($"[FUENTE: {item.FileName} | RELEVANCIA: {item.Score:P0}]");
                sb.AppendLine(item.Content);
                sb.AppendLine("---");
            }
            sb.AppendLine("=== FIN CASOS ===");

            return sb.ToString();
        }

        private string BuildSystemPrompt(AgentRequest request, string ragContext)
        {
            return LoadPromptTemplate()
                .Replace("{{analysisResults}}", request.Metadata.GetValueOrDefault("analysisResults", ""))
                .Replace("{{ragContext}}", ragContext)
                .Replace("{{clientName}}", request.Metadata.GetValueOrDefault("clientName", "No especificado"))
                .Replace("{{clientIndustry}}", request.Metadata.GetValueOrDefault("clientIndustry", "No especificado"))
                .Replace("{{clientCountry}}", request.Metadata.GetValueOrDefault("clientCountry", "No especificado"))
                .Replace("{{focusCompanyType}}", request.Metadata.GetValueOrDefault("focusCompanyType", "No especificado"))
                .Replace("{{focusContactRole}}", request.Metadata.GetValueOrDefault("focusContactRole", "No especificado"))
                .Replace("{{language}}", request.Metadata.GetValueOrDefault("language", "es"));
        }

        private static string LoadPromptTemplate()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "Application.Agents.PortfolioAgent.Prompts.SystemPrompt.txt";

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"No se encontró: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
