using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IAccountPlanRepository
    {
        Task<List<AccountPlan>> GetBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default);
        Task<AccountPlan?> GetLatestBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default);
        Task<AccountPlan> CreateAsync(AccountPlan plan, CancellationToken ct = default);
    }
}
