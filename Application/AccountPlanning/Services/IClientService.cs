using Domain.Entities;

namespace Application.AccountPlanning.Services
{
    public interface IClientService
    {
        Task<Client?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<Client>> GetAllAsync(string? userId = null, CancellationToken ct = default);
        Task<Client> CreateAsync(Client client, CancellationToken ct = default);
        Task<Client> UpdateAsync(Client client, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
