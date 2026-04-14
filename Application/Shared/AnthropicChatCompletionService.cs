using Anthropic.SDK;
using Anthropic.SDK.Messaging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Runtime.CompilerServices;

namespace Application.Shared
{
    /// <summary>
    /// Implementación de IChatCompletionService para Anthropic Claude.
    /// Compatible con el pipeline de Semantic Kernel sin conector oficial.
    /// Lee OpenAIPromptExecutionSettings para reutilizar temperatura y maxTokens sin tocar los agentes.
    /// </summary>
    public class AnthropicChatCompletionService : IChatCompletionService
    {
        private readonly AnthropicClient _client;
        private readonly string _modelId;

        public IReadOnlyDictionary<string, object?> Attributes =>
            new Dictionary<string, object?> { ["ModelId"] = _modelId };

        public AnthropicChatCompletionService(string apiKey, string modelId)
        {
            _client = new AnthropicClient(apiKey);
            _modelId = modelId;
        }

        public async Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
            ChatHistory chatHistory,
            PromptExecutionSettings? executionSettings = null,
            Kernel? kernel = null,
            CancellationToken cancellationToken = default)
        {
            var (system, messages) = ConvertHistory(chatHistory);
            var (maxTokens, temperature) = ExtractSettings(executionSettings);

            var request = new MessageParameters
            {
                Model = _modelId,
                MaxTokens = maxTokens,
                Messages = messages,
                System = system.Count > 0 ? system : null,
                Temperature = temperature
            };

            var response = await _client.Messages.GetClaudeMessageAsync(request, cancellationToken);
            var text = response.Content.OfType<Anthropic.SDK.Messaging.TextContent>()
                               .FirstOrDefault()?.Text ?? string.Empty;

            return [new ChatMessageContent(AuthorRole.Assistant, text)];
        }

        public async IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
            ChatHistory chatHistory,
            PromptExecutionSettings? executionSettings = null,
            Kernel? kernel = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var results = await GetChatMessageContentsAsync(chatHistory, executionSettings, kernel, cancellationToken);
            foreach (var result in results)
                yield return new StreamingChatMessageContent(result.Role, result.Content);
        }

        private static (List<SystemMessage> system, List<Message> messages) ConvertHistory(ChatHistory chatHistory)
        {
            var system = new List<SystemMessage>();
            var messages = new List<Message>();

            foreach (var msg in chatHistory)
            {
                if (msg.Role == AuthorRole.System)
                {
                    system.Add(new SystemMessage(msg.Content ?? string.Empty));
                }
                else if (msg.Role == AuthorRole.User)
                {
                    messages.Add(new Message
                    {
                        Role = RoleType.User,
                        Content = new List<ContentBase> { new Anthropic.SDK.Messaging.TextContent { Text = msg.Content ?? string.Empty } }
                    });
                }
                else if (msg.Role == AuthorRole.Assistant)
                {
                    messages.Add(new Message
                    {
                        Role = RoleType.Assistant,
                        Content = new List<ContentBase> { new Anthropic.SDK.Messaging.TextContent { Text = msg.Content ?? string.Empty } }
                    });
                }
            }

            return (system, messages);
        }

        private static (int maxTokens, decimal temperature) ExtractSettings(PromptExecutionSettings? settings)
        {
            int maxTokens = 4096;
            decimal temperature = 1.0m;

            if (settings is Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings oai)
            {
                if (oai.MaxTokens.HasValue) maxTokens = oai.MaxTokens.Value;
                if (oai.Temperature.HasValue) temperature = (decimal)oai.Temperature.Value;
            }

            return (maxTokens, temperature);
        }
    }
}
