using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Adapters
{
    /// <summary>
    /// Adaptador de búsqueda web usando Tavily Search API.
    /// https://docs.tavily.com/documentation/api-reference/endpoint/search
    /// </summary>
    public class TavilyWebSearchAdapter : IWebSearchAdapter
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly ILogger<TavilyWebSearchAdapter> _logger;
        private const string ApiUrl = "https://api.tavily.com/search";

        public string ProviderName => "Tavily";
        public bool IsEnabled => !string.IsNullOrWhiteSpace(_apiKey);
        public int Priority => 10; // Segundo — tier gratuito limitado, solo para complementar

        public TavilyWebSearchAdapter(string apiKey, ILogger<TavilyWebSearchAdapter> logger)
        {
            _apiKey = apiKey;
            _logger = logger;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        }

        public async Task<List<WebSearchResult>> SearchAsync(
            string query, int maxResults = 10, CancellationToken ct = default)
        {
            if (!IsEnabled)
            {
                _logger.LogWarning("[Tavily] API key no configurada. Saltando.");
                return [];
            }

            var request = new TavilyRequest
            {
                Query = query,
                MaxResults = Math.Min(maxResults, 10),
                SearchDepth = "basic",
                IncludeAnswer = false
            };

            try
            {
                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var response = await _http.PostAsync(ApiUrl, content, ct);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("[Tavily] HTTP {Status}: {Body}", (int)response.StatusCode, errorBody.Length > 300 ? errorBody[..300] : errorBody);
                    return [];
                }

                var responseBody = await response.Content.ReadAsStringAsync(ct);
                var result = JsonSerializer.Deserialize<TavilyResponse>(responseBody);

                var results = (result?.Results ?? []).Select(r => new WebSearchResult(
                    Title: r.Title ?? "",
                    Snippet: r.Content ?? "",
                    Url: r.Url ?? "",
                    PublishedDate: null,
                    Provider: ProviderName
                )).ToList();

                _logger.LogInformation(
                    "[Tavily] Query='{Query}' → {Count} resultados", query, results.Count);

                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Tavily] Error buscando '{Query}'", query);
                return [];
            }
        }

        // ─── DTOs internos para la API de Tavily ────────────────────────────────

        private class TavilyRequest
        {
            [JsonPropertyName("query")]
            public string Query { get; set; } = "";

            [JsonPropertyName("max_results")]
            public int MaxResults { get; set; } = 5;

            [JsonPropertyName("search_depth")]
            public string SearchDepth { get; set; } = "basic";

            [JsonPropertyName("include_answer")]
            public bool IncludeAnswer { get; set; }
        }

        private class TavilyResponse
        {
            [JsonPropertyName("results")]
            public List<TavilyResultItem> Results { get; set; } = [];
        }

        private class TavilyResultItem
        {
            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("content")]
            public string? Content { get; set; }

            [JsonPropertyName("url")]
            public string? Url { get; set; }

            [JsonPropertyName("score")]
            public double Score { get; set; }
        }
    }
}
