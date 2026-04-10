using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;

namespace Infrastructure.Persistence
{
    public class ResearchResultRepository : IResearchResultRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<ResearchResultRepository> _logger;

        public ResearchResultRepository(string connectionString, ILogger<ResearchResultRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task<List<ResearchResult>> GetBySessionIdAsync(Guid planningSessionId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, PlanningSessionId, Source, SourceName, SourceUrl, SourceDate,
                       Title, Snippet, Relevance, Category, CreatedAt
                FROM ResearchResults
                WHERE PlanningSessionId = @SessionId
                ORDER BY Relevance DESC
                """;
            cmd.Parameters.AddWithValue("@SessionId", planningSessionId);

            var results = new List<ResearchResult>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                results.Add(MapResult(reader));

            return results;
        }

        public async Task<ResearchResult> CreateAsync(ResearchResult result, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            await InsertAsync(conn, result, ct);
            return result;
        }

        public async Task CreateBatchAsync(List<ResearchResult> results, CancellationToken ct = default)
        {
            if (results.Count == 0) return;

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var tx = conn.BeginTransaction();

            try
            {
                foreach (var result in results)
                    await InsertAsync(conn, result, ct, tx);

                await tx.CommitAsync(ct);

                _logger.LogInformation(
                    "[ResearchResultRepo] Batch insertado. Count={Count} SessionId={Id}",
                    results.Count, results[0].PlanningSessionId);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        private static async Task InsertAsync(
            SqlConnection conn, ResearchResult r, CancellationToken ct, SqlTransaction? tx = null)
        {
            var cmd = conn.CreateCommand();
            if (tx != null) cmd.Transaction = tx;

            cmd.CommandText = """
                INSERT INTO ResearchResults
                    (Id, PlanningSessionId, Source, SourceName, SourceUrl, SourceDate,
                     Title, Snippet, Relevance, Category, CreatedAt)
                VALUES
                    (@Id, @SessionId, @Source, @SourceName, @SourceUrl, @SourceDate,
                     @Title, @Snippet, @Relevance, @Category, @CreatedAt)
                """;

            cmd.Parameters.AddWithValue("@Id", r.Id);
            cmd.Parameters.AddWithValue("@SessionId", r.PlanningSessionId);
            cmd.Parameters.AddWithValue("@Source", (int)r.Source);
            cmd.Parameters.AddWithValue("@SourceName", r.SourceName);
            cmd.Parameters.AddWithValue("@SourceUrl", r.SourceUrl);
            cmd.Parameters.AddWithValue("@SourceDate", (object?)r.SourceDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Title", r.Title);
            cmd.Parameters.AddWithValue("@Snippet", r.Snippet);
            cmd.Parameters.AddWithValue("@Relevance", r.Relevance);
            cmd.Parameters.AddWithValue("@Category", r.Category);
            cmd.Parameters.AddWithValue("@CreatedAt", r.CreatedAt);

            await cmd.ExecuteNonQueryAsync(ct);
        }

        private static ResearchResult MapResult(SqlDataReader reader)
        {
            return new ResearchResult
            {
                Id                = reader.GetGuid(0),
                PlanningSessionId = reader.GetGuid(1),
                Source            = (ResearchSource)reader.GetInt32(2),
                SourceName        = reader.GetString(3),
                SourceUrl         = reader.GetString(4),
                SourceDate        = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                Title             = reader.GetString(6),
                Snippet           = reader.GetString(7),
                Relevance         = reader.GetDouble(8),
                Category          = reader.GetString(9),
                CreatedAt         = reader.GetDateTime(10)
            };
        }
    }
}
