using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.AccountPlanning.Services
{
    /// <summary>
    /// Ejecuta proveedores de búsqueda web en orden de prioridad.
    /// Solo llama al siguiente proveedor si el anterior no retornó suficientes resultados.
    /// Esto optimiza costos: OpenAI primero (ya se paga), Tavily solo para lo que faltó.
    /// </summary>
    public class WebSearchService : IWebSearchService
    {
        private readonly IEnumerable<IWebSearchAdapter> _adapters;
        private readonly ILogger<WebSearchService> _logger;

        private const int MinResultsToSkipNext = 2; // Si un proveedor retorna >= 2 results, no llamar al siguiente

        public WebSearchService(
            IEnumerable<IWebSearchAdapter> adapters,
            ILogger<WebSearchService> logger)
        {
            _adapters = adapters;
            _logger = logger;
        }

        public async Task<List<WebSearchResult>> SearchAsync(
            string query, int maxResults = 10, CancellationToken ct = default)
        {
            var enabledAdapters = _adapters
                .Where(a => a.IsEnabled)
                .OrderBy(a => a.Priority)
                .ToList();

            if (enabledAdapters.Count == 0)
            {
                _logger.LogWarning("[WebSearchService] No hay proveedores habilitados.");
                return [];
            }

            var allResults = new List<WebSearchResult>();

            foreach (var adapter in enabledAdapters)
            {
                var results = await SearchSafe(adapter, query, maxResults, ct);
                allResults.AddRange(results);

                if (results.Count >= MinResultsToSkipNext)
                {
                    _logger.LogInformation(
                        "[WebSearchService] {Provider} retornó {Count} resultados. Suficiente, saltando proveedores restantes.",
                        adapter.ProviderName, results.Count);
                    break;
                }

                _logger.LogInformation(
                    "[WebSearchService] {Provider} retornó {Count} resultados (< {Min}). Consultando siguiente proveedor.",
                    adapter.ProviderName, results.Count, MinResultsToSkipNext);
            }

            // Deduplicar por URL
            var deduplicated = allResults
                .GroupBy(r => NormalizeUrl(r.Url))
                .Select(g => g.First())
                .Take(maxResults)
                .ToList();

            _logger.LogInformation(
                "[WebSearchService] Query='{Query}' → {Total} resultados de {Providers}",
                query, deduplicated.Count,
                string.Join("+", deduplicated.Select(r => r.Provider).Distinct()));

            return deduplicated;
        }

        public List<(string Name, bool IsEnabled)> GetProviders()
        {
            return _adapters
                .OrderBy(a => a.Priority)
                .Select(a => (a.ProviderName, a.IsEnabled))
                .ToList();
        }

        private async Task<List<WebSearchResult>> SearchSafe(
            IWebSearchAdapter adapter, string query, int maxResults, CancellationToken ct)
        {
            try
            {
                return await adapter.SearchAsync(query, maxResults, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "[WebSearchService] Error en {Provider}. Continuando.",
                    adapter.ProviderName);
                return [];
            }
        }

        private static string NormalizeUrl(string url)
        {
            return url.ToLowerInvariant().TrimEnd('/').Replace("www.", "");
        }
    }
}
