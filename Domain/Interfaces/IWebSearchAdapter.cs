namespace Domain.Interfaces
{
    /// <summary>
    /// Puerto para un proveedor individual de búsqueda web.
    /// Cada implementación (Tavily, Bing, Google, SerpAPI) implementa esta interfaz.
    /// </summary>
    public interface IWebSearchAdapter
    {
        /// <summary>Nombre del proveedor (ej: "Tavily", "Bing", "Google")</summary>
        string ProviderName { get; }

        /// <summary>Si el proveedor está habilitado y configurado correctamente</summary>
        bool IsEnabled { get; }

        /// <summary>Prioridad de ejecución (menor = primero). Proveedores con menor costo primero.</summary>
        int Priority { get; }

        Task<List<WebSearchResult>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default);
    }

    /// <summary>
    /// Servicio que agrega resultados de múltiples proveedores de búsqueda.
    /// </summary>
    public interface IWebSearchService
    {
        /// <summary>Busca en todos los proveedores activos y agrega resultados sin duplicados.</summary>
        Task<List<WebSearchResult>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default);

        /// <summary>Lista los proveedores disponibles y su estado.</summary>
        List<(string Name, bool IsEnabled)> GetProviders();
    }

    public record WebSearchResult(
        string Title,
        string Snippet,
        string Url,
        DateTime? PublishedDate,
        string Provider // qué proveedor retornó este resultado
    );
}
