using Domain.Entities;

namespace Domain.Interfaces
{
    public interface IClientRepository
    {
        Task<Client?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<Client>> GetAllAsync(string? createdByUserId = null, CancellationToken ct = default);
        Task<Client> CreateAsync(Client client, CancellationToken ct = default);
        Task<Client> UpdateAsync(Client client, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
