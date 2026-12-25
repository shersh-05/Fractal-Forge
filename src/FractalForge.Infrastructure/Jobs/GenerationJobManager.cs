using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Validation;
using FractalForge.Infrastructure.Services;

namespace FractalForge.Infrastructure.Jobs;

public sealed class GenerationJobManager(IFractalGenerationService generationService)
{
    private static readonly TimeSpan JobRetentionPeriod = TimeSpan.FromMinutes(30);
    
    private const int MaxConcurrentJobs = 2;
    private const int MaxTotalJobs = 10;

    private readonly Lock _syncRoot = new();
    private readonly Dictionary<Guid, GenerationJob> _jobs = new();
    private readonly SemaphoreSlim _executionSemaphore = new(MaxConcurrentJobs, MaxConcurrentJobs);

    public Guid Enqueue(GenerationOptions options)
    {
        var validationErrors = GenerationOptionsValidator.Validate(options);

        if (validationErrors.Count > 0)
            throw new ArgumentException(
                "Invalid generation options:" + Environment.NewLine +
                string.Join(Environment.NewLine, validationErrors),
                nameof(options));

        GenerationJob job;

        lock (_syncRoot)
        {
            RemoveExpiredJobs();

            if (_jobs.Count >= MaxTotalJobs)
                RemoveOldestFinishedJob();

            if (_jobs.Count >= MaxTotalJobs)
                throw new InvalidOperationException("The generation queue is full.");

            job = new GenerationJob( Guid.NewGuid(), options, DateTimeOffset.UtcNow);

            _jobs.Add(job.Id, job);
        }

        _ = Task.Run(() => ExecuteJobAsync(job));

        return job.Id;
    }

    public GenerationJobSnapshot? GetSnapshot(Guid id)
    {
        lock (_syncRoot)
        {
            return _jobs.TryGetValue(id, out var job)
                ? job.CreateSnapshot()
                : null;
        }
    }

    public bool TryGetPng(Guid id, out byte[]? pngBytes)
    {
        lock (_syncRoot)
        {
            if (!_jobs.TryGetValue(id, out var job) || job.Status != GenerationJobStatus.Completed || job.PngBytes is null)
            {
                pngBytes = null;
                return false;
            }

            pngBytes = [.. job.PngBytes];
            return true;
        }
    }

    public bool Cancel(Guid id)
    {
        lock (_syncRoot)
        {
            if (!_jobs.TryGetValue(id, out var job))
                return false;

            if (job.Status is GenerationJobStatus.Completed or GenerationJobStatus.Cancelled or GenerationJobStatus.Failed)
                return false;

            job.CancellationTokenSource.Cancel();

            return true;
        }
    }

    private async Task ExecuteJobAsync(GenerationJob job)
    {
        try
        {
            await _executionSemaphore.WaitAsync(job.CancellationTokenSource.Token);
        }
        catch (OperationCanceledException) when (job.CancellationTokenSource.IsCancellationRequested)
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Cancelled;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }

            job.CancellationTokenSource.Dispose();
            return;
        }

        try
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Running;
                job.StartedAt = DateTimeOffset.UtcNow;
            }

            var progress = new JobProgress(this, job.Id);

            var pngBytes = generationService.Generate(
                job.Options,
                progress,
                job.CancellationTokenSource.Token);

            job.CancellationTokenSource.Token.ThrowIfCancellationRequested();

            lock (_syncRoot)
            {
                job.PngBytes = pngBytes;
                job.Progress = new GenerationProgress(
                    job.Options.Iterations,
                    job.Options.Iterations);
                job.Status = GenerationJobStatus.Completed;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }
        }
        catch (OperationCanceledException) when (job.CancellationTokenSource.IsCancellationRequested)
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Cancelled;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }
        }
        catch (Exception exception)
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Failed;
                job.ErrorMessage = exception.Message;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }
        }
        finally
        {
            _executionSemaphore.Release();
            job.CancellationTokenSource.Dispose();
        }
    }

    private void UpdateProgress(Guid id, GenerationProgress progress)
    {
        lock (_syncRoot)
        {
            if (!_jobs.TryGetValue(id, out var job) || job.Status != GenerationJobStatus.Running)
                return;

            var completed = Math.Clamp(progress.CompletedIterations, 0, job.Options.Iterations);

            job.Progress = new GenerationProgress(completed, job.Options.Iterations);
        }
    }

    private class JobProgress(GenerationJobManager manager, Guid jobId) : IProgress<GenerationProgress>
    {
        public void Report(GenerationProgress value) => manager.UpdateProgress(jobId, value);
    }
    
    private void RemoveExpiredJobs()
    {
        var expirationTime = DateTimeOffset.UtcNow - JobRetentionPeriod;

        var expiredJobIds = _jobs.Values
            .Where(job =>
                IsFinished(job.Status) &&
                job.FinishedAt.HasValue &&
                job.FinishedAt.Value < expirationTime)
            .Select(job => job.Id)
            .ToArray();

        foreach (var jobId in expiredJobIds)
            _jobs.Remove(jobId);
    }

    private void RemoveOldestFinishedJob()
    {
        var oldestFinishedJob = _jobs.Values
            .Where(job => IsFinished(job.Status))
            .OrderBy(job => job.FinishedAt)
            .FirstOrDefault();

        if (oldestFinishedJob is not null)
            _jobs.Remove(oldestFinishedJob.Id);
    }

    private static bool IsFinished(GenerationJobStatus status)
    {
        return status is
            GenerationJobStatus.Completed or
            GenerationJobStatus.Cancelled or
            GenerationJobStatus.Failed;
    }
}