using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;

namespace Infrastructure.Persistence
{
    public class BackgroundJobRepository : IBackgroundJobRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<BackgroundJobRepository> _logger;

        public BackgroundJobRepository(string connectionString, ILogger<BackgroundJobRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        // ─── GetByIdAsync ─────────────────────────────────────────────────────────

        public async Task<BackgroundJob?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, JobType, ReferenceId, Status, Progress, CurrentStep,
                       ErrorMessage, LockedBy, LockedAt, CreatedAt, StartedAt, CompletedAt
                FROM BackgroundJobs
                WHERE Id = @Id
                """;
            cmd.Parameters.AddWithValue("@Id", id);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;
            return MapJob(reader);
        }

        // ─── GetByReferenceIdAsync ────────────────────────────────────────────────

        public async Task<List<BackgroundJob>> GetByReferenceIdAsync(Guid referenceId, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, JobType, ReferenceId, Status, Progress, CurrentStep,
                       ErrorMessage, LockedBy, LockedAt, CreatedAt, StartedAt, CompletedAt
                FROM BackgroundJobs
                WHERE ReferenceId = @ReferenceId
                ORDER BY CreatedAt DESC
                """;
            cmd.Parameters.AddWithValue("@ReferenceId", referenceId);

            var jobs = new List<BackgroundJob>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                jobs.Add(MapJob(reader));

            return jobs;
        }

        // ─── CreateAsync ──────────────────────────────────────────────────────────

        public async Task<BackgroundJob> CreateAsync(BackgroundJob job, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO BackgroundJobs
                    (Id, JobType, ReferenceId, Status, Progress, CurrentStep, CreatedAt)
                VALUES
                    (@Id, @JobType, @ReferenceId, @Status, @Progress, @CurrentStep, @CreatedAt)
                """;

            cmd.Parameters.AddWithValue("@Id", job.Id);
            cmd.Parameters.AddWithValue("@JobType", (int)job.JobType);
            cmd.Parameters.AddWithValue("@ReferenceId", job.ReferenceId);
            cmd.Parameters.AddWithValue("@Status", (int)job.Status);
            cmd.Parameters.AddWithValue("@Progress", job.Progress);
            cmd.Parameters.AddWithValue("@CurrentStep", (object?)job.CurrentStep ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CreatedAt", job.CreatedAt);

            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogInformation(
                "[BackgroundJobRepo] Job creado. Id={Id} Type={Type} Ref={Ref}",
                job.Id, job.JobType, job.ReferenceId);

            return job;
        }

        // ─── TryDequeueAsync ──────────────────────────────────────────────────────

        public async Task<BackgroundJob?> TryDequeueAsync(
            string workerId,
            BackgroundJobType? jobType = null,
            CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            // Lock optimista: toma el primer job en cola y lo marca como Running.
            // Si otro worker lo tomó primero, @@ROWCOUNT = 0 y retornamos null.
            var cmd = conn.CreateCommand();

            var jobTypeFilter = jobType.HasValue
                ? "AND JobType = @JobType"
                : string.Empty;

            // Paso 1: Intentar tomar un job
            cmd.CommandText = $"""
                UPDATE TOP (1) BackgroundJobs
                SET Status = @RunningStatus,
                    LockedBy = @WorkerId,
                    LockedAt = SYSUTCDATETIME(),
                    StartedAt = SYSUTCDATETIME()
                OUTPUT INSERTED.Id
                WHERE Status = @QueuedStatus
                  AND LockedBy IS NULL
                  {jobTypeFilter}
                """;

            cmd.Parameters.AddWithValue("@RunningStatus", (int)BackgroundJobStatus.Running);
            cmd.Parameters.AddWithValue("@QueuedStatus", (int)BackgroundJobStatus.Queued);
            cmd.Parameters.AddWithValue("@WorkerId", workerId);

            if (jobType.HasValue)
                cmd.Parameters.AddWithValue("@JobType", (int)jobType.Value);

            var result = await cmd.ExecuteScalarAsync(ct);
            if (result == null) return null;

            var jobId = (Guid)result;

            _logger.LogInformation(
                "[BackgroundJobRepo] Job tomado. Id={Id} Worker={Worker}",
                jobId, workerId);

            // Paso 2: Leer el job completo
            return await GetByIdAsync(jobId, ct);
        }

        // ─── UpdateProgressAsync ──────────────────────────────────────────────────

        public async Task UpdateProgressAsync(Guid id, int progress, string currentStep, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE BackgroundJobs
                SET Progress = @Progress, CurrentStep = @CurrentStep
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Progress", progress);
            cmd.Parameters.AddWithValue("@CurrentStep", currentStep);
            cmd.Parameters.AddWithValue("@Id", id);

            await cmd.ExecuteNonQueryAsync(ct);
        }

        // ─── CompleteAsync ────────────────────────────────────────────────────────

        public async Task CompleteAsync(Guid id, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE BackgroundJobs
                SET Status = @Status, Progress = 100, CompletedAt = SYSUTCDATETIME()
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Status", (int)BackgroundJobStatus.Completed);
            cmd.Parameters.AddWithValue("@Id", id);

            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogInformation("[BackgroundJobRepo] Job completado. Id={Id}", id);
        }

        // ─── FailAsync ────────────────────────────────────────────────────────────

        public async Task FailAsync(Guid id, string errorMessage, CancellationToken ct = default)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE BackgroundJobs
                SET Status = @Status, ErrorMessage = @Error, CompletedAt = SYSUTCDATETIME()
                WHERE Id = @Id
                """;

            cmd.Parameters.AddWithValue("@Status", (int)BackgroundJobStatus.Failed);
            cmd.Parameters.AddWithValue("@Error", errorMessage);
            cmd.Parameters.AddWithValue("@Id", id);

            await cmd.ExecuteNonQueryAsync(ct);

            _logger.LogError("[BackgroundJobRepo] Job fallido. Id={Id} Error={Error}", id, errorMessage);
        }

        // ─── Mapper ───────────────────────────────────────────────────────────────

        private static BackgroundJob MapJob(SqlDataReader reader)
        {
            return new BackgroundJob
            {
                Id           = reader.GetGuid(0),
                JobType      = (BackgroundJobType)reader.GetInt32(1),
                ReferenceId  = reader.GetGuid(2),
                Status       = (BackgroundJobStatus)reader.GetInt32(3),
                Progress     = reader.GetInt32(4),
                CurrentStep  = reader.IsDBNull(5) ? null : reader.GetString(5),
                ErrorMessage = reader.IsDBNull(6) ? null : reader.GetString(6),
                LockedBy     = reader.IsDBNull(7) ? null : reader.GetString(7),
                LockedAt     = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                CreatedAt    = reader.GetDateTime(9),
                StartedAt    = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
                CompletedAt  = reader.IsDBNull(11) ? null : reader.GetDateTime(11)
            };
        }
    }
}
