using Domain.Interfaces;

namespace Infrastructure.Services
{
    /// <summary>
    /// Stub de IKnowledgeIngestionService cuando Qdrant no está configurado.
    /// Permite que los agentes se resuelvan sin error de DI.
    /// </summary>
    public class NullKnowledgeIngestionService : IKnowledgeIngestionService
    {
        public Task<IngestionResult> IngestFilesAsync(
            List<KnowledgeFileInput> files, string category, CancellationToken ct = default)
            => Task.FromResult(new IngestionResult(false, 0, 0, [], ["Knowledge base not configured"], DateTime.UtcNow));

        public Task<KnowledgeSearchResult> SearchAsync(
            string query, int topK = 5, CancellationToken ct = default)
            => Task.FromResult(new KnowledgeSearchResult([]));

        public Task<CollectionStatus> GetStatusAsync(CancellationToken ct = default)
            => Task.FromResult(new CollectionStatus(false, 0, "not-configured"));

        public Task DeleteCollectionAsync(CancellationToken ct = default)
            => Task.CompletedTask;
    }
}
