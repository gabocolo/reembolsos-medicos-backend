using Application.Shared;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Reflection;

namespace Application.Agents.AnalysisAgent
{
    /// <summary>
    /// Agente batch que sintetiza los hallazgos de DeepResearch
    /// en insights accionables, oportunidades y comparativa de sector.
    /// Se ejecuta desde el Worker, después del DeepResearchAgent.
    /// </summary>
    public class AnalysisAgentRunner : BaseAgentRunner
    {
        public override AgentType AgentType => AgentType.AnalysisAgent;

        private readonly KernelConfig _kernelConfig;
        private readonly ILoggerFactory _loggerFactory;

        public AnalysisAgentRunner(
            KernelConfig kernelConfig,
            ILoggerFactory loggerFactory,
            IDecisionLogger decisionLogger)
            : base(decisionLogger, loggerFactory.CreateLogger<AnalysisAgentRunner>())
        {
            _kernelConfig = kernelConfig;
            _loggerFactory = loggerFactory;
        }

        protected override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct)
        {
            var systemPrompt = BuildSystemPrompt(request);

            var kernel = KernelFactory.Create(_kernelConfig, _loggerFactory);
            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            var chatHistory = new ChatHistory(systemPrompt);
            chatHistory.AddUserMessage(
                "Analiza los hallazgos de investigación y genera el informe de análisis estratégico.");

            var response = await chatService.GetChatMessageContentAsync(
                chatHistory,
                new Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings
                {
                    Temperature = 0.4,
                    MaxTokens = 10000,
                    ResponseFormat = "json_object"
                },
                kernel,
                ct);

            var content = response.Content ?? string.Empty;

            return AgentResult.Ok(request.RequestId, content, new List<AgentArtifact>
            {
                new()
                {
                    Type = "Analysis",
                    Label = "Análisis estratégico completado",
                    Value = request.Metadata.GetValueOrDefault("clientName", "unknown")
                }
            });
        }

        private string BuildSystemPrompt(AgentRequest request)
        {
            return LoadPromptTemplate()
                .Replace("{{researchResults}}", request.Metadata.GetValueOrDefault("researchResults", ""))
                .Replace("{{clientName}}", request.Metadata.GetValueOrDefault("clientName", "No especificado"))
                .Replace("{{clientIndustry}}", request.Metadata.GetValueOrDefault("clientIndustry", "No especificado"))
                .Replace("{{clientCountry}}", request.Metadata.GetValueOrDefault("clientCountry", "No especificado"))
                .Replace("{{language}}", request.Metadata.GetValueOrDefault("language", "es"));
        }

        private static string LoadPromptTemplate()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "Application.Agents.AnalysisAgent.Prompts.SystemPrompt.txt";

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"No se encontró: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
