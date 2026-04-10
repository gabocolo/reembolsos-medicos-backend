using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.AccountPlanning.Services
{
    public class BackgroundJobService : IBackgroundJobService
    {
        private readonly IBackgroundJobRepository _repository;
        private readonly ILogger<BackgroundJobService> _logger;

        public BackgroundJobService(IBackgroundJobRepository repository, ILogger<BackgroundJobService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task<BackgroundJob> EnqueueAsync(
            BackgroundJobType jobType,
            Guid referenceId,
            CancellationToken ct = default)
        {
            var job = new BackgroundJob
            {
                JobType = jobType,
                ReferenceId = referenceId,
                Status = BackgroundJobStatus.Queued
            };

            var created = await _repository.CreateAsync(job, ct);

            _logger.LogInformation(
                "[BackgroundJobService] Job encolado. Id={Id} Type={Type} Ref={Ref}",
                created.Id, jobType, referenceId);

            return created;
        }

        public async Task<BackgroundJob?> GetStatusAsync(Guid jobId, CancellationToken ct = default)
        {
            return await _repository.GetByIdAsync(jobId, ct);
        }

        public async Task<List<BackgroundJob>> GetByReferenceAsync(Guid referenceId, CancellationToken ct = default)
        {
            return await _repository.GetByReferenceIdAsync(referenceId, ct);
        }
    }
}
