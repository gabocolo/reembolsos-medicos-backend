namespace Domain.Interfaces
{
    /// <summary>
    /// Búsqueda web en portales confiables configurables.
    /// La implementación concreta puede usar Bing Search API, Google Custom Search, etc.
    /// </summary>
    public interface IWebSearchAdapter
    {
        Task<List<WebSearchResult>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default);
    }

    public record WebSearchResult(
        string Title,
        string Snippet,
        string Url,
        DateTime? PublishedDate
    );
}
