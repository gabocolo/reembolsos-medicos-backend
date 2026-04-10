using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IPlanningSessionRepository
    {
        Task<PlanningSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<PlanningSession>> GetByClientIdAsync(Guid clientId, CancellationToken ct = default);
        Task<List<PlanningSession>> GetByUserIdAsync(string userId, CancellationToken ct = default);
        Task<PlanningSession> CreateAsync(PlanningSession session, CancellationToken ct = default);
        Task<PlanningSession> UpdateAsync(PlanningSession session, CancellationToken ct = default);
        Task UpdateStatusAsync(Guid id, PlanningSessionStatus status, CancellationToken ct = default);
    }
}
