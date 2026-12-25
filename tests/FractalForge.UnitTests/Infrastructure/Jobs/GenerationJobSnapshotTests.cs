using FractalForge.Core.Generation;
using FractalForge.Infrastructure.Jobs;
using Xunit;

namespace FractalForge.UnitTests.Infrastructure.Jobs;

public sealed class GenerationJobSnapshotTests
{
    [Fact]
    public void GenerationJobSnapshot_StoresAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow;
        var startedAt = createdAt.AddSeconds(1);
        var finishedAt = startedAt.AddSeconds(5);

        var progress = new GenerationProgress(10000, 10000);

        // Act
        var snapshot = new GenerationJobSnapshot(
            id,
            GenerationJobStatus.Completed,
            createdAt,
            startedAt,
            finishedAt,
            progress,
            null);

        // Assert
        Assert.Equal(id, snapshot.Id);
        Assert.Equal(GenerationJobStatus.Completed, snapshot.Status);
        Assert.Equal(createdAt, snapshot.CreatedAt);
        Assert.Equal(startedAt, snapshot.StartedAt);
        Assert.Equal(finishedAt, snapshot.FinishedAt);
        Assert.Equal(progress, snapshot.Progress);
        Assert.Null(snapshot.ErrorMessage);
    }

    [Fact]
    public void GenerationJobSnapshot_AllowsMissingOptionalValues()
    {
        // Arrange
        var progress = new GenerationProgress(0, 10000);

        // Act
        var snapshot = new GenerationJobSnapshot(
            Guid.NewGuid(),
            GenerationJobStatus.Queued,
            DateTimeOffset.UtcNow,
            null,
            null,
            progress,
            null);

        // Assert
        Assert.Null(snapshot.StartedAt);
        Assert.Null(snapshot.FinishedAt);
        Assert.Null(snapshot.ErrorMessage);
    }
}