using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;

namespace Infrastructure.Persistence
{
    public class ClientRepository : IClientRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<ClientRepository> _logger;

        public ClientRepository(string connectionString, ILogger<ClientRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        // ─── GetByIdAsync ─────────────────────────────────────────────────────────

        public async Task<Client?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, Name, Industry, Country, Website, Description,
                       LinkedInUrl, CreatedByUserId, CreatedAt, UpdatedAt
                FROM Clients
                WHERE Id = @Id
                """;
            cmd.Parameters.AddWithValue("@Id", id);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;
            return MapClient(reader);
        }

        // ─── GetAllAsync ──────────────────────────────────────────────────────────

        public async Task<List<Client>> GetAllAsync(string? createdByUserId = null, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();

            if (!string.IsNullOrEmpty(createdByUserId))
            {
                cmd.CommandText = """
                    SELECT Id, Name, Industry, Country, Website, Description,
                           LinkedInUrl, CreatedByUserId, CreatedAt, UpdatedAt
                    FROM Clients
                    WHERE CreatedByUserId = @UserId
                    ORDER BY UpdatedAt DESC
                    """;
                cmd.Parameters.AddWithValue("@UserId", createdByUserId);
            }
            else
            {
                cmd.CommandText = """
                    SELECT Id, Name, Industry, Country, Website, Description,
                           LinkedInUrl, CreatedByUserId, CreatedAt, UpdatedAt
                    FROM Clients
                    ORDER BY UpdatedAt DESC
                    """;
            }

            var clients = new List<Client>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                clients.Add(MapClient(reader));

            return clients;
        }

        // ─── CreateAsync ──────────────────────────────────────────────────────────

        public async Task<Client> CreateAsync(Client client, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Clients
                    (Id, Name, Industry, Country, Website, Description,
                     LinkedInUrl, CreatedByUserId, CreatedAt, UpdatedAt)
                VALUES
                    (@Id, @Name, @Industry, @Country, @Website, @Description,
                     @LinkedInUrl, @CreatedByUserId, @CreatedAt, @UpdatedAt)
                """;

            cmd.Parameters.AddWithValue("@Id", client.Id);
            cmd.Parameters.AddWithValue("@Name", client.Name);
            cmd.Parameters.AddWithValue("@Industry", client.Industry);
            cmd.Parameters.AddWithValue("@Country", client.Country);
            cmd.Parameters.AddWithValue("@Website", (object?)client.Website ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Description", (object?)client.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LinkedInUrl", (object?)client.LinkedInUrl ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CreatedByUserId", client.CreatedByUserId);
            cmd.Parameters.AddWithValue("@CreatedAt", client.CreatedAt);
            cmd.Parameters.AddWithValue("@UpdatedAt", client.UpdatedAt);

            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogInformation("[ClientRepo] Cliente creado. Id={Id} Name={Name}", client.Id, client.Name);
            return client;
        }

        // ─── UpdateAsync ──────────────────────────────────────────────────────────

        public async Task<Client> UpdateAsync(Client client, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE Clients
                SET Name = @Name,
                    Industry = @Industry,
                    Country = @Country,
                    Website = @Website,
                    Description = @Description,
                    LinkedInUrl = @LinkedInUrl,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Name", client.Name);
            cmd.Parameters.AddWithValue("@Industry", client.Industry);
            cmd.Parameters.AddWithValue("@Country", client.Country);
            cmd.Parameters.AddWithValue("@Website", (object?)client.Website ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Description", (object?)client.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LinkedInUrl", (object?)client.LinkedInUrl ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Id", client.Id);

            await cmd.ExecuteNonQueryAsync(ct);
            return client;
        }

        // ─── DeleteAsync ──────────────────────────────────────────────────────────

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var tx = conn.BeginTransaction();

            try
            {
                // Delete in FK order: AccountPlans + ResearchResults → BackgroundJobs → PlanningSessions → Client
                var deleteChildren = conn.CreateCommand();
                deleteChildren.Transaction = tx;
                deleteChildren.CommandText = @"
                    DELETE FROM AccountPlans WHERE PlanningSessionId IN (SELECT Id FROM PlanningSessions WHERE ClientId = @Id);
                    DELETE FROM ResearchResults WHERE PlanningSessionId IN (SELECT Id FROM PlanningSessions WHERE ClientId = @Id);
                    DELETE FROM BackgroundJobs WHERE ReferenceId IN (SELECT Id FROM PlanningSessions WHERE ClientId = @Id);
                    DELETE FROM PlanningSessions WHERE ClientId = @Id;
                    DELETE FROM Clients WHERE Id = @Id;
                ";
                deleteChildren.Parameters.AddWithValue("@Id", id);

                var rows = await deleteChildren.ExecuteNonQueryAsync(ct);
                await tx.CommitAsync(ct);
                return rows > 0;
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        // ─── Mapper ───────────────────────────────────────────────────────────────

        private static Client MapClient(SqlDataReader reader)
        {
            return new Client
            {
                Id              = reader.GetGuid(0),
                Name            = reader.GetString(1),
                Industry        = reader.GetString(2),
                Country         = reader.GetString(3),
                Website         = reader.IsDBNull(4) ? null : reader.GetString(4),
                Description     = reader.IsDBNull(5) ? null : reader.GetString(5),
                LinkedInUrl     = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreatedByUserId = reader.GetString(7),
                CreatedAt       = reader.GetDateTime(8),
                UpdatedAt       = reader.GetDateTime(9)
            };
        }
    }
}
