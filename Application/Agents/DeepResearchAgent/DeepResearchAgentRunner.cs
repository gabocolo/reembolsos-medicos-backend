using Application.Shared;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Reflection;

namespace Application.Agents.DeepResearchAgent
{
    /// <summary>
    /// Agente batch que ejecuta investigación profunda de una empresa.
    /// NO es conversacional — se ejecuta desde un Worker, no desde SSE.
    /// Recibe datos del cliente en Metadata y genera un perfil completo.
    /// </summary>
    public class DeepResearchAgentRunner : BaseAgentRunner
    {
        public override AgentType AgentType => AgentType.DeepResearchAgent;

        private readonly KernelConfig _kernelConfig;
        private readonly ILoggerFactory _loggerFactory;

        public DeepResearchAgentRunner(
            KernelConfig kernelConfig,
            ILoggerFactory loggerFactory,
            IDecisionLogger decisionLogger)
            : base(decisionLogger, loggerFactory.CreateLogger<DeepResearchAgentRunner>())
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
            chatHistory.AddUserMessage(request.UserMessage);

            var response = await chatService.GetChatMessageContentAsync(
                chatHistory,
                new Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings
                {
                    Temperature = 0.3,
                    MaxTokens = 8000
                },
                kernel,
                ct);

            var content = response.Content ?? string.Empty;

            return AgentResult.Ok(request.RequestId, content, new List<AgentArtifact>
            {
                new()
                {
                    Type = "DeepResearch",
                    Label = "Investigación profunda completada",
                    Value = request.Metadata.GetValueOrDefault("clientName", "unknown")
                }
            });
        }

        private string BuildSystemPrompt(AgentRequest request)
        {
            return LoadPromptTemplate()
                .Replace("{{clientName}}", request.Metadata.GetValueOrDefault("clientName", "No especificado"))
                .Replace("{{clientIndustry}}", request.Metadata.GetValueOrDefault("clientIndustry", "No especificado"))
                .Replace("{{clientCountry}}", request.Metadata.GetValueOrDefault("clientCountry", "No especificado"))
                .Replace("{{clientWebsite}}", request.Metadata.GetValueOrDefault("clientWebsite", "No disponible"))
                .Replace("{{linkedInData}}", request.Metadata.GetValueOrDefault("linkedInData", "No disponible"))
                .Replace("{{language}}", request.Metadata.GetValueOrDefault("language", "es"));
        }

        private static string LoadPromptTemplate()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "Application.Agents.DeepResearchAgent.Prompts.SystemPrompt.txt";

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"No se encontró: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
