using Application.Shared;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Application.Agents.IntentExtractionAgent
{
    /// <summary>
    /// Agente conversacional que se presenta con los datos del cliente,
    /// pregunta si el comercial quiere agregar algo, y hace un resumen rápido
    /// para confirmar identidad antes de la investigación profunda.
    ///
    /// Recibe datos del cliente en Metadata:
    ///   - clientName, clientIndustry, clientCountry, clientWebsite, clientLinkedIn, clientDescription
    /// </summary>
    public class IntentExtractionAgentRunner : BaseConversationalAgentRunner
    {
        public override AgentType AgentType => AgentType.IntentExtractionAgent;

        protected override double Temperature => 0.3;
        protected override int MaxTokens => 3000;

        public IntentExtractionAgentRunner(
            KernelConfig kernelConfig,
            ILoggerFactory loggerFactory,
            IDecisionLogger decisionLogger,
            ConversationService conversationService)
            : base(
                kernelConfig,
                loggerFactory,
                decisionLogger,
                conversationService,
                loggerFactory.CreateLogger<IntentExtractionAgentRunner>())
        {
        }

        protected override string BuildSystemPrompt(AgentRequest request, Guid sessionId)
        {
            return LoadPromptTemplate()
                .Replace("{{userName}}", request.UserName)
                .Replace("{{sessionId}}", sessionId.ToString())
                .Replace("{{language}}", request.Metadata.GetValueOrDefault("language", "es"))
                .Replace("{{clientName}}", request.Metadata.GetValueOrDefault("clientName", "No especificado"))
                .Replace("{{clientIndustry}}", request.Metadata.GetValueOrDefault("clientIndustry", "No especificado"))
                .Replace("{{clientCountry}}", request.Metadata.GetValueOrDefault("clientCountry", "No especificado"))
                .Replace("{{clientWebsite}}", request.Metadata.GetValueOrDefault("clientWebsite", "No disponible"))
                .Replace("{{clientLinkedIn}}", request.Metadata.GetValueOrDefault("clientLinkedIn", "No disponible"))
                .Replace("{{clientDescription}}", request.Metadata.GetValueOrDefault("clientDescription", ""));
        }

        private static string LoadPromptTemplate()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "Application.Agents.IntentExtractionAgent.Prompts.SystemPrompt.txt";

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"No se encontró el recurso embebido: {resourceName}");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
