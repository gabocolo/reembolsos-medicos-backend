using Application.Shared;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Application.Agents.QuickResearchAgent
{
    /// <summary>
    /// Agente conversacional que genera un resumen rápido de una empresa
    /// para que el comercial confirme identidad antes de la investigación profunda.
    /// No hace búsqueda web real — usa el conocimiento del LLM.
    /// </summary>
    public class QuickResearchAgentRunner : BaseConversationalAgentRunner
    {
        public override AgentType AgentType => AgentType.QuickResearchAgent;

        protected override double Temperature => 0.3;
        protected override int MaxTokens => 3000;

        public QuickResearchAgentRunner(
            KernelConfig kernelConfig,
            ILoggerFactory loggerFactory,
            IDecisionLogger decisionLogger,
            ConversationService conversationService)
            : base(
                kernelConfig,
                loggerFactory,
                decisionLogger,
                conversationService,
                loggerFactory.CreateLogger<QuickResearchAgentRunner>())
        {
        }

        protected override string BuildSystemPrompt(AgentRequest request, Guid sessionId)
        {
            var clientName = request.Metadata.GetValueOrDefault("clientName", "No especificado");
            var clientIndustry = request.Metadata.GetValueOrDefault("clientIndustry", "No especificado");
            var clientCountry = request.Metadata.GetValueOrDefault("clientCountry", "No especificado");
            var language = request.Metadata.GetValueOrDefault("language", "es");

            return LoadPromptTemplate()
                .Replace("{{userName}}", request.UserName)
                .Replace("{{sessionId}}", sessionId.ToString())
                .Replace("{{clientName}}", clientName)
                .Replace("{{clientIndustry}}", clientIndustry)
                .Replace("{{clientCountry}}", clientCountry)
                .Replace("{{language}}", language);
        }

        private static string LoadPromptTemplate()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "Application.Agents.QuickResearchAgent.Prompts.SystemPrompt.txt";

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"No se encontró el recurso embebido: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
