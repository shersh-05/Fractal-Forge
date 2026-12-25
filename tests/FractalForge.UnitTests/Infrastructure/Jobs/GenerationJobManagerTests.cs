using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Infrastructure.Jobs;
using FractalForge.Infrastructure.Services;
using Xunit;

namespace FractalForge.UnitTests.Infrastructure.Jobs;

public sealed class GenerationJobManagerTests
{
    [Fact]
    public async Task Enqueue_ValidOptions_CompletesJobAndStoresPng()
    {
        // Arrange
        byte[] expectedPng = [1, 2, 3, 4];

        var generationService = new FakeFractalGenerationService(expectedPng);
        var manager = new GenerationJobManager(generationService);

        var options = new GenerationOptions();

        // Act
        var jobId = manager.Enqueue(options);

        // Assert
        var initialSnapshot = manager.GetSnapshot(jobId);

        Assert.NotNull(initialSnapshot);
        Assert.Equal(jobId, initialSnapshot.Id);

        var completed = await WaitForStatusAsync(manager, jobId, GenerationJobStatus.Completed);

        Assert.True(completed);

        var finalSnapshot = manager.GetSnapshot(jobId);

        Assert.NotNull(finalSnapshot);
        Assert.Equal(GenerationJobStatus.Completed, finalSnapshot.Status);
        Assert.NotNull(finalSnapshot.StartedAt);
        Assert.NotNull(finalSnapshot.FinishedAt);
        Assert.Equal(options.Iterations, finalSnapshot.Progress.CompletedIterations);

        var pngAvailable = manager.TryGetPng(jobId, out var actualPng);

        Assert.True(pngAvailable);
        Assert.Equal(expectedPng, actualPng);
        
        var secondDownloadAvailable = manager.TryGetPng(jobId, out var secondPng);

        Assert.False(secondDownloadAvailable);
        Assert.Null(secondPng);

        Assert.True(generationService.WasCalled);
    }
    
    [Fact]
    public async Task Enqueue_GenerationFails_SetsFailedStatus()
    {
        // Arrange
        var generationService = new FailingFractalGenerationService();
        var manager = new GenerationJobManager(generationService);

        var options = new GenerationOptions();

        // Act
        var jobId = manager.Enqueue(options);

        var failed = await WaitForStatusAsync(manager, jobId, GenerationJobStatus.Failed);

        // Assert
        Assert.True(failed);

        var snapshot = manager.GetSnapshot(jobId);

        Assert.NotNull(snapshot);
        Assert.Equal(GenerationJobStatus.Failed, snapshot.Status);
        Assert.Equal(
            "Не удалось выполнить генерацию. Попробуйте изменить параметры и повторить запуск.",
            snapshot.ErrorMessage);
        Assert.NotNull(snapshot.FinishedAt);

        Assert.False(manager.TryGetPng(jobId, out var pngBytes));
        Assert.Null(pngBytes);
    }
    
    [Fact]
    public async Task Cancel_RunningJob_SetsCancelledStatus()
    {
        // Arrange
        var generationService = new BlockingFractalGenerationService();
        var manager = new GenerationJobManager(generationService);

        var options = new GenerationOptions();

        // Act
        var jobId = manager.Enqueue(options);

        var started = await generationService.WaitUntilStartedAsync(TimeSpan.FromSeconds(5));

        Assert.True(started);

        var cancelled = manager.Cancel(jobId);

        var finished = await WaitForStatusAsync(manager, jobId, GenerationJobStatus.Cancelled);

        // Assert
        Assert.True(cancelled);
        Assert.True(finished);

        var snapshot = manager.GetSnapshot(jobId);

        Assert.NotNull(snapshot);
        Assert.Equal(GenerationJobStatus.Cancelled, snapshot.Status);
        Assert.NotNull(snapshot.FinishedAt);

        Assert.False(manager.TryGetPng(jobId, out var pngBytes));
        Assert.Null(pngBytes);
    }
    
    [Fact]
    public async Task Enqueue_ThreeJobs_RunsAtMostTwoJobsConcurrently()
    {
        // Arrange
        var generationService = new ConcurrencyTrackingGenerationService();
        var manager = new GenerationJobManager(generationService);

        var options = new GenerationOptions();

        // Act
        var jobIds = new[]
        {
            manager.Enqueue(options),
            manager.Enqueue(options),
            manager.Enqueue(options)
        };

        var twoJobsStarted = await generationService.WaitUntilTwoStartedAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.True(twoJobsStarted);
        Assert.Equal(2, generationService.StartedCount);
        Assert.Equal(2, generationService.MaxActiveCount);

        generationService.Release();

        var allCompleted = await WaitForAllCompletedAsync(manager, jobIds, TimeSpan.FromSeconds(10));

        Assert.True(allCompleted);

        Assert.Equal(3, generationService.StartedCount);
        Assert.Equal(2, generationService.MaxActiveCount);

        foreach (var jobId in jobIds)
        {
            var snapshot = manager.GetSnapshot(jobId);

            Assert.NotNull(snapshot);
            Assert.Equal(GenerationJobStatus.Completed, snapshot.Status);
        }
    }
    
    [Fact]
    public async Task Enqueue_WhenJobLimitReached_RemovesOldestFinishedJob()
    {
        // Arrange
        var generationService = new FakeFractalGenerationService(
            [1, 2, 3, 4]);

        var manager = new GenerationJobManager(generationService);
        var options = new GenerationOptions();

        var jobIds = new List<Guid>();

        // Act
        for (var i = 0; i < 10; i++)
        {
            var jobId = manager.Enqueue(options);
            jobIds.Add(jobId);

            var completed = await WaitForStatusAsync(manager, jobId, GenerationJobStatus.Completed);

            Assert.True(completed);
        }

        var eleventhJobId = manager.Enqueue(options);

        var eleventhCompleted = await WaitForStatusAsync(manager, eleventhJobId, GenerationJobStatus.Completed);

        // Assert
        Assert.True(eleventhCompleted);

        Assert.Null(manager.GetSnapshot(jobIds[0]));

        Assert.NotNull(manager.GetSnapshot(jobIds[1]));
        Assert.NotNull(manager.GetSnapshot(eleventhJobId));
    }

    private static async Task<bool> WaitForStatusAsync(
        GenerationJobManager manager,
        Guid jobId,
        GenerationJobStatus expectedStatus)
    {
        var timeout = TimeSpan.FromSeconds(5);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            var snapshot = manager.GetSnapshot(jobId);

            if (snapshot?.Status == expectedStatus)
                return true;

            if (snapshot?.Status is GenerationJobStatus.Completed or GenerationJobStatus.Failed or GenerationJobStatus.Cancelled)
                return snapshot.Status == expectedStatus;

            await Task.Delay(10);
        }

        return false;
    }
    
    private static async Task<bool> WaitForAllCompletedAsync(GenerationJobManager manager, Guid[] jobIds, TimeSpan timeout)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        while (stopwatch.Elapsed < timeout)
        {
            var allCompleted = jobIds.All(jobId =>
            {
                var snapshot = manager.GetSnapshot(jobId);

                return snapshot?.Status == GenerationJobStatus.Completed;
            });

            if (allCompleted) return true;

            await Task.Delay(10);
        }

        return false;
    }

    private sealed class FakeFractalGenerationService(byte[] pngBytes) : IFractalGenerationService
    {
        public bool WasCalled { get; private set; }

        public byte[] Generate(
            GenerationOptions options,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;

            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(new GenerationProgress(options.Iterations, options.Iterations));

            return pngBytes;
        }
    }
    
    private sealed class FailingFractalGenerationService : IFractalGenerationService
    {
        public byte[] Generate(
            GenerationOptions options,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default) 
            => throw new InvalidOperationException("Test generation failure.");
    }
    
    private sealed class BlockingFractalGenerationService : IFractalGenerationService
    {
        private readonly TaskCompletionSource<bool> _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<bool> WaitUntilStartedAsync(TimeSpan timeout)
        {
            try
            {
                await _started.Task.WaitAsync(timeout);
                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        public byte[] Generate(
            GenerationOptions options,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            _started.TrySetResult(true);

            cancellationToken.WaitHandle.WaitOne();

            cancellationToken.ThrowIfCancellationRequested();

            return [1, 2, 3, 4];
        }
    }
    
    private sealed class ConcurrencyTrackingGenerationService : IFractalGenerationService
    {
        private readonly TaskCompletionSource<bool> _twoJobsStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _releaseGate = new(false);

        private int _activeCount;
        private int _maxActiveCount;
        private int _startedCount;

        public int StartedCount => Volatile.Read(ref _startedCount);
        public int MaxActiveCount => Volatile.Read(ref _maxActiveCount);

        public async Task<bool> WaitUntilTwoStartedAsync(TimeSpan timeout)
        {
            try
            {
                await _twoJobsStarted.Task.WaitAsync(timeout);
                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        public void Release() => _releaseGate.Set();

        public byte[] Generate(
            GenerationOptions options,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _startedCount);

            var currentActive = Interlocked.Increment(ref _activeCount);

            UpdateMaximum(currentActive);

            if (currentActive == 2)
                _twoJobsStarted.TrySetResult(true);

            try
            {
                _releaseGate.Wait(cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                progress?.Report(new GenerationProgress(options.Iterations, options.Iterations));

                return [1, 2, 3, 4];
            }
            finally
            {
                Interlocked.Decrement(ref _activeCount);
            }
        }

        private void UpdateMaximum(int currentActive)
        {
            while (true)
            {
                var currentMaximum = Volatile.Read(ref _maxActiveCount);

                if (currentActive <= currentMaximum) return;

                var previousMaximum = Interlocked.CompareExchange( ref _maxActiveCount, currentActive, currentMaximum);

                if (previousMaximum == currentMaximum) return;
            }
        }
    }
}