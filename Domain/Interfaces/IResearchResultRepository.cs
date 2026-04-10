using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IResearchResultRepository
    {
        Task<List<ResearchResult>> GetBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default);
        Task<ResearchResult> CreateAsync(ResearchResult result, CancellationToken ct = default);
        Task CreateBatchAsync(List<ResearchResult> results, CancellationToken ct = default);
    }
}
