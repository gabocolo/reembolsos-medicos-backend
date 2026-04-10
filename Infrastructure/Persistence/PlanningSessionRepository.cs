using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;

namespace Infrastructure.Persistence
{
    public class PlanningSessionRepository : IPlanningSessionRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<PlanningSessionRepository> _logger;

        public PlanningSessionRepository(string connectionString, ILogger<PlanningSessionRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        // ─── GetByIdAsync ─────────────────────────────────────────────────────────

        public async Task<PlanningSession?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, ClientId, Status, ConversationSessionId, UserIntent,
                       QuickSearchSummary, FocusCompanyType, FocusContactRole,
                       Language, LinkedInManualData, CreatedByUserId, CreatedAt, UpdatedAt
                FROM PlanningSessions
                WHERE Id = @Id
                """;
            cmd.Parameters.AddWithValue("@Id", id);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;
            return MapSession(reader);
        }

        // ─── GetByClientIdAsync ───────────────────────────────────────────────────

        public async Task<List<PlanningSession>> GetByClientIdAsync(Guid clientId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, ClientId, Status, ConversationSessionId, UserIntent,
                       QuickSearchSummary, FocusCompanyType, FocusContactRole,
                       Language, LinkedInManualData, CreatedByUserId, CreatedAt, UpdatedAt
                FROM PlanningSessions
                WHERE ClientId = @ClientId
                ORDER BY CreatedAt DESC
                """;
            cmd.Parameters.AddWithValue("@ClientId", clientId);

            return await ReadListAsync(cmd, ct);
        }

        // ─── GetByUserIdAsync ─────────────────────────────────────────────────────

        public async Task<List<PlanningSession>> GetByUserIdAsync(string userId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, ClientId, Status, ConversationSessionId, UserIntent,
                       QuickSearchSummary, FocusCompanyType, FocusContactRole,
                       Language, LinkedInManualData, CreatedByUserId, CreatedAt, UpdatedAt
                FROM PlanningSessions
                WHERE CreatedByUserId = @UserId
                ORDER BY UpdatedAt DESC
                """;
            cmd.Parameters.AddWithValue("@UserId", userId);

            return await ReadListAsync(cmd, ct);
        }

        // ─── CreateAsync ──────────────────────────────────────────────────────────

        public async Task<PlanningSession> CreateAsync(PlanningSession session, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO PlanningSessions
                    (Id, ClientId, Status, ConversationSessionId, UserIntent,
                     QuickSearchSummary, FocusCompanyType, FocusContactRole,
                     Language, LinkedInManualData, CreatedByUserId, CreatedAt, UpdatedAt)
                VALUES
                    (@Id, @ClientId, @Status, @ConversationSessionId, @UserIntent,
                     @QuickSearchSummary, @FocusCompanyType, @FocusContactRole,
                     @Language, @LinkedInManualData, @CreatedByUserId, @CreatedAt, @UpdatedAt)
                """;

            AddSessionParams(cmd, session);
            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogInformation(
                "[PlanningSessionRepo] Sesión creada. Id={Id} ClientId={ClientId}",
                session.Id, session.ClientId);

            return session;
        }

        // ─── UpdateAsync ──────────────────────────────────────────────────────────

        public async Task<PlanningSession> UpdateAsync(PlanningSession session, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE PlanningSessions
                SET Status = @Status,
                    UserIntent = @UserIntent,
                    QuickSearchSummary = @QuickSearchSummary,
                    FocusCompanyType = @FocusCompanyType,
                    FocusContactRole = @FocusContactRole,
                    Language = @Language,
                    LinkedInManualData = @LinkedInManualData,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Status", (int)session.Status);
            cmd.Parameters.AddWithValue("@UserIntent", (object?)session.UserIntent ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@QuickSearchSummary", (object?)session.QuickSearchSummary ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FocusCompanyType", (object?)session.FocusCompanyType ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FocusContactRole", (object?)session.FocusContactRole ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Language", session.Language);
            cmd.Parameters.AddWithValue("@LinkedInManualData", (object?)session.LinkedInManualData ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Id", session.Id);

            await cmd.ExecuteNonQueryAsync(ct);
            return session;
        }

        // ─── UpdateStatusAsync ────────────────────────────────────────────────────

        public async Task UpdateStatusAsync(Guid id, PlanningSessionStatus status, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE PlanningSessions
                SET Status = @Status, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Status", (int)status);
            cmd.Parameters.AddWithValue("@Id", id);

            await cmd.ExecuteNonQueryAsync(ct);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private static async Task<List<PlanningSession>> ReadListAsync(SqlCommand cmd, CancellationToken ct)
        {
            var sessions = new List<PlanningSession>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                sessions.Add(MapSession(reader));
            return sessions;
        }

        private static void AddSessionParams(SqlCommand cmd, PlanningSession s)
        {
            cmd.Parameters.AddWithValue("@Id", s.Id);
            cmd.Parameters.AddWithValue("@ClientId", s.ClientId);
            cmd.Parameters.AddWithValue("@Status", (int)s.Status);
            cmd.Parameters.AddWithValue("@ConversationSessionId", s.ConversationSessionId);
            cmd.Parameters.AddWithValue("@UserIntent", (object?)s.UserIntent ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@QuickSearchSummary", (object?)s.QuickSearchSummary ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FocusCompanyType", (object?)s.FocusCompanyType ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FocusContactRole", (object?)s.FocusContactRole ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Language", s.Language);
            cmd.Parameters.AddWithValue("@LinkedInManualData", (object?)s.LinkedInManualData ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CreatedByUserId", s.CreatedByUserId);
            cmd.Parameters.AddWithValue("@CreatedAt", s.CreatedAt);
            cmd.Parameters.AddWithValue("@UpdatedAt", s.UpdatedAt);
        }

        private static PlanningSession MapSession(SqlDataReader reader)
        {
            return new PlanningSession
            {
                Id                    = reader.GetGuid(0),
                ClientId              = reader.GetGuid(1),
                Status                = (PlanningSessionStatus)reader.GetInt32(2),
                ConversationSessionId = reader.GetGuid(3),
                UserIntent            = reader.IsDBNull(4) ? null : reader.GetString(4),
                QuickSearchSummary    = reader.IsDBNull(5) ? null : reader.GetString(5),
                FocusCompanyType      = reader.IsDBNull(6) ? null : reader.GetString(6),
                FocusContactRole      = reader.IsDBNull(7) ? null : reader.GetString(7),
                Language              = reader.GetString(8),
                LinkedInManualData    = reader.IsDBNull(9) ? null : reader.GetString(9),
                CreatedByUserId       = reader.GetString(10),
                CreatedAt             = reader.GetDateTime(11),
                UpdatedAt             = reader.GetDateTime(12)
            };
        }
    }
}
