using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;

namespace Infrastructure.Persistence
{
    public class AccountPlanRepository : IAccountPlanRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<AccountPlanRepository> _logger;

        public AccountPlanRepository(string connectionString, ILogger<AccountPlanRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<List<AccountPlan>> GetBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, PlanningSessionId, Version, Language, Content, CreatedAt
                FROM AccountPlans
                WHERE PlanningSessionId = @SessionId
                ORDER BY Version DESC
                """;
            cmd.Parameters.AddWithValue("@SessionId", planningSessionId);

            var plans = new List<AccountPlan>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                plans.Add(MapPlan(reader));

            return plans;
        }

        public async Task<AccountPlan?> GetLatestBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT TOP 1 Id, PlanningSessionId, Version, Language, Content, CreatedAt
                FROM AccountPlans
                WHERE PlanningSessionId = @SessionId
                ORDER BY Version DESC
                """;
            cmd.Parameters.AddWithValue("@SessionId", planningSessionId);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;
            return MapPlan(reader);
        }

        public async Task<AccountPlan> CreateAsync(AccountPlan plan, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            // Auto-incrementar version
            var versionCmd = conn.CreateCommand();
            versionCmd.CommandText = """
                SELECT ISNULL(MAX(Version), 0) + 1
                FROM AccountPlans
                WHERE PlanningSessionId = @SessionId
                """;
            versionCmd.Parameters.AddWithValue("@SessionId", plan.PlanningSessionId);
            plan.Version = (int)(await versionCmd.ExecuteScalarAsync(ct))!;

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO AccountPlans
                    (Id, PlanningSessionId, Version, Language, Content, CreatedAt)
                VALUES
                    (@Id, @SessionId, @Version, @Language, @Content, @CreatedAt)
                """;

            cmd.Parameters.AddWithValue("@Id", plan.Id);
            cmd.Parameters.AddWithValue("@SessionId", plan.PlanningSessionId);
            cmd.Parameters.AddWithValue("@Version", plan.Version);
            cmd.Parameters.AddWithValue("@Language", plan.Language);
            cmd.Parameters.AddWithValue("@Content", plan.Content);
            cmd.Parameters.AddWithValue("@CreatedAt", plan.CreatedAt);

            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogInformation(
                "[AccountPlanRepo] Plan creado. Id={Id} SessionId={SessionId} Version={V}",
                plan.Id, plan.PlanningSessionId, plan.Version);

            return plan;
        }

        private static AccountPlan MapPlan(SqlDataReader reader)
        {
            return new AccountPlan
            {
                Id                = reader.GetGuid(0),
                PlanningSessionId = reader.GetGuid(1),
                Version           = reader.GetInt32(2),
                Language          = reader.GetString(3),
                Content           = reader.GetString(4),
                CreatedAt         = reader.GetDateTime(5)
            };
        }
    }
}
