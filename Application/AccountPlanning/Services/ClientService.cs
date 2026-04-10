using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.AccountPlanning.Services
{
    public class ClientService : IClientService
    {
        private readonly IClientRepository _repository;
        private readonly ILogger<ClientService> _logger;

        public ClientService(IClientRepository repository, ILogger<ClientService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public Task<Client?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => _repository.GetByIdAsync(id, ct);

        public Task<List<Client>> GetAllAsync(string? userId = null, CancellationToken ct = default)
            => _repository.GetAllAsync(userId, ct);

        public async Task<Client> CreateAsync(Client client, CancellationToken ct = default)
        {
            var created = await _repository.CreateAsync(client, ct);
            _logger.LogInformation("[ClientService] Cliente creado. Id={Id}", created.Id);
            return created;
        }

        public async Task<Client> UpdateAsync(Client client, CancellationToken ct = default)
        {
            var existing = await _repository.GetByIdAsync(client.Id, ct)
                ?? throw new KeyNotFoundException($"Cliente no encontrado: {client.Id}");

            existing.Name = client.Name;
            existing.Industry = client.Industry;
            existing.Country = client.Country;
            existing.Website = client.Website;
            existing.Description = client.Description;
            existing.LinkedInUrl = client.LinkedInUrl;

            return await _repository.UpdateAsync(existing, ct);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
            => _repository.DeleteAsync(id, ct);
    }
}
