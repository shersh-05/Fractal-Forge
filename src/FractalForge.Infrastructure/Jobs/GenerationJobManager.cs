using System.Diagnostics;
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Validation;
using FractalForge.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FractalForge.Infrastructure.Jobs;

public sealed class GenerationJobManager
{
    private static readonly TimeSpan JobRetentionPeriod =
        TimeSpan.FromMinutes(30);

    private const int MaxConcurrentJobs = 2;
    private const int MaxTotalJobs = 10;

    private const string SafeErrorMessage =
        "Не удалось выполнить генерацию. " +
        "Попробуйте изменить параметры и повторить запуск.";

    private readonly IFractalGenerationService _generationService;
    private readonly ILogger<GenerationJobManager> _logger;

    private readonly Lock _syncRoot = new();

    private readonly Dictionary<Guid, GenerationJob> _jobs = new();

    private readonly SemaphoreSlim _executionSemaphore =
        new(MaxConcurrentJobs, MaxConcurrentJobs);

    public GenerationJobManager(
        IFractalGenerationService generationService,
        ILogger<GenerationJobManager>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(generationService);

        _generationService = generationService;

        _logger = logger ??
            NullLogger<GenerationJobManager>.Instance;
    }

    public Guid Enqueue(GenerationOptions options)
    {
        var validationErrors = GenerationOptionsValidator.Validate(options);

        if (validationErrors.Count > 0)
        {
            throw new ArgumentException(
                "Invalid generation options:" +
                Environment.NewLine +
                string.Join(Environment.NewLine, validationErrors),
                nameof(options));
        }

        GenerationJob job;
        int removedJobsCount;

        lock (_syncRoot)
        {
            removedJobsCount = RemoveExpiredJobsCore();

            if (_jobs.Count >= MaxTotalJobs)
                RemoveOldestFinishedJob();

            if (_jobs.Count >= MaxTotalJobs)
                throw new InvalidOperationException("The generation queue is full.");

            job = new GenerationJob( Guid.NewGuid(), options, DateTimeOffset.UtcNow);

            _jobs.Add(job.Id, job);
        }

        if (removedJobsCount > 0)
            _logger.LogInformation("Removed {Count} expired generation jobs.", removedJobsCount);

        _logger.LogInformation(
            "Generation job {JobId} queued. " +
            "Image: {Width}x{Height}, " +
            "iterations: {Iterations}, " +
            "parallelism: {Parallelism}, " +
            "palette: {Palette}.",
            job.Id,
            options.Width,
            options.Height,
            options.Iterations,
            options.Parallelism,
            options.Palette);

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

            pngBytes = job.PngBytes;

            job.PngBytes = null;

            _logger.LogInformation(
                "PNG for generation job {JobId} was retrieved. " +
                "Image data released from temporary storage.",
                id);

            return true;
        }
    }

    public bool Cancel(Guid id)
    {
        lock (_syncRoot)
        {
            if (!_jobs.TryGetValue(id, out var job))
                return false;

            if (IsFinished(job.Status))
                return false;

            job.CancellationTokenSource.Cancel();

            _logger.LogInformation("Cancellation requested for generation job {JobId}.", id);

            return true;
        }
    }

    public int CleanupExpiredJobs()
    {
        int removedCount;

        lock (_syncRoot)
        {
            removedCount = RemoveExpiredJobsCore();
        }

        if (removedCount > 0)
            _logger.LogInformation("Removed {Count} expired generation jobs.", removedCount);

        return removedCount;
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

            _logger.LogInformation("Generation job {JobId} was cancelled before execution.", job.Id);

            job.CancellationTokenSource.Dispose();

            return;
        }

        var startedTimestamp = Stopwatch.GetTimestamp();

        try
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Running;
                job.StartedAt = DateTimeOffset.UtcNow;
            }

            _logger.LogInformation("Generation job {JobId} started.", job.Id);

            var progress = new JobProgress(this, job.Id);

            var pngBytes = _generationService.Generate(
                job.Options,
                progress,
                job.CancellationTokenSource.Token);

            job.CancellationTokenSource.Token.ThrowIfCancellationRequested();

            if (pngBytes.Length == 0)
                throw new InvalidOperationException("Generation service returned an empty PNG image.");

            lock (_syncRoot)
            {
                job.PngBytes = pngBytes;
                job.Progress = new GenerationProgress(job.Options.Iterations, job.Options.Iterations);
                job.Status = GenerationJobStatus.Completed;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }

            _logger.LogInformation(
                "Generation job {JobId} completed in {ElapsedMs:F0} ms.",
                job.Id,
                Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
        }
        catch (OperationCanceledException)
            when (job.CancellationTokenSource.IsCancellationRequested)
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Cancelled;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }

            _logger.LogInformation("Generation job {JobId} was cancelled.", job.Id);
        }
        catch (Exception exception)
        {
            lock (_syncRoot)
            {
                job.Status = GenerationJobStatus.Failed;
                job.ErrorMessage = SafeErrorMessage;
                job.FinishedAt = DateTimeOffset.UtcNow;
            }

            _logger.LogError(
                exception,
                "Generation job {JobId} failed. " +
                "Image: {Width}x{Height}, " +
                "iterations: {Iterations}, " +
                "parallelism: {Parallelism}.",
                job.Id,
                job.Options.Width,
                job.Options.Height,
                job.Options.Iterations,
                job.Options.Parallelism);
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


    private int RemoveExpiredJobsCore()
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
        {
            if (!_jobs.TryGetValue(jobId, out var job))
                continue;

            job.PngBytes = null;

            _jobs.Remove(jobId);
        }

        return expiredJobIds.Length;
    }

    private void RemoveOldestFinishedJob()
    {
        var oldestFinishedJob = _jobs.Values
            .Where(job => IsFinished(job.Status))
            .OrderBy(job => job.FinishedAt)
            .FirstOrDefault();

        if (oldestFinishedJob is null) return;

        oldestFinishedJob.PngBytes = null;

        _jobs.Remove(oldestFinishedJob.Id);

        _logger.LogInformation("Removed oldest finished generation job {JobId}.", oldestFinishedJob.Id);
    }

    private static bool IsFinished(GenerationJobStatus status)
        => status is
            GenerationJobStatus.Completed or
            GenerationJobStatus.Cancelled or
            GenerationJobStatus.Failed;
}