using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Adapters
{
    /// <summary>
    /// Adaptador de búsqueda web usando OpenAI Responses API con tool web_search_preview.
    /// Reutiliza la misma API key de OpenAI que ya usan los agentes.
    /// </summary>
    public class OpenAiWebSearchAdapter : IWebSearchAdapter
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _model;
        private readonly ILogger<OpenAiWebSearchAdapter> _logger;
        private const string ApiUrl = "https://api.openai.com/v1/responses";

        public string ProviderName => "OpenAI";
        public bool IsEnabled => !string.IsNullOrWhiteSpace(_apiKey);
        public int Priority => 1; // Primero — ya se paga la cuota de OpenAI

        public OpenAiWebSearchAdapter(string apiKey, ILogger<OpenAiWebSearchAdapter> logger, string model = "gpt-4o-mini")
        {
            _apiKey = apiKey;
            _model = model;
            _logger = logger;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        }

        public async Task<List<WebSearchResult>> SearchAsync(
            string query, int maxResults = 10, CancellationToken ct = default)
        {
            if (!IsEnabled)
            {
                _logger.LogWarning("[OpenAI WebSearch] API key no configurada.");
                return [];
            }

            var request = new OpenAiSearchRequest
            {
                Model = _model,
                Tools = [new ToolDef { Type = "web_search_preview" }],
                Input = $"Busca en la web: {query}. Retorna los {maxResults} resultados más relevantes con título, resumen breve y URL."
            };

            try
            {
                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var response = await _http.PostAsync(ApiUrl, content, ct);

                var body = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("[OpenAI WebSearch] HTTP {Status}: {Body}", (int)response.StatusCode, body.Length > 500 ? body[..500] : body);
                    return [];
                }

                // Parse response — output is an array with different item types
                using var doc = JsonDocument.Parse(body);
                var results = new List<WebSearchResult>();

                if (doc.RootElement.TryGetProperty("output", out var output))
                {
                    foreach (var item in output.EnumerateArray())
                    {
                        var type = item.GetProperty("type").GetString() ?? "";

                        // web_search_call contains search_results array
                        if (type == "web_search_call" && item.TryGetProperty("search_results", out var searchResults))
                        {
                            foreach (var sr in searchResults.EnumerateArray())
                            {
                                results.Add(new WebSearchResult(
                                    Title: sr.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "",
                                    Snippet: sr.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "",
                                    Url: sr.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "",
                                    PublishedDate: null,
                                    Provider: ProviderName
                                ));
                            }
                        }

                        // message with annotations may also contain URL citations
                        if (type == "message" && item.TryGetProperty("content", out var contentArr))
                        {
                            foreach (var c in contentArr.EnumerateArray())
                            {
                                if (c.TryGetProperty("annotations", out var annotations))
                                {
                                    foreach (var ann in annotations.EnumerateArray())
                                    {
                                        if (ann.TryGetProperty("url", out var annUrl))
                                        {
                                            var url = annUrl.GetString() ?? "";
                                            if (!string.IsNullOrEmpty(url) && !results.Any(r => r.Url == url))
                                            {
                                                results.Add(new WebSearchResult(
                                                    Title: ann.TryGetProperty("title", out var at) ? at.GetString() ?? url : url,
                                                    Snippet: "",
                                                    Url: url,
                                                    PublishedDate: null,
                                                    Provider: ProviderName
                                                ));
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                _logger.LogInformation(
                    "[OpenAI WebSearch] Query='{Query}' → {Count} resultados", query, results.Count);

                return results.Take(maxResults).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[OpenAI WebSearch] Error buscando '{Query}'", query);
                return [];
            }
        }

        // ─── DTO de request ──────────────────────────────────────────────────────

        private class OpenAiSearchRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = "";

            [JsonPropertyName("tools")]
            public List<ToolDef> Tools { get; set; } = [];

            [JsonPropertyName("input")]
            public string Input { get; set; } = "";
        }

        private class ToolDef
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "";
        }
    }
}
