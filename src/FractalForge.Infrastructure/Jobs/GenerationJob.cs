using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;

namespace FractalForge.Infrastructure.Jobs;

internal sealed class GenerationJob(Guid id, GenerationOptions options, DateTimeOffset createdAt)
{
    public Guid Id { get; } = id;
    public GenerationOptions Options { get; } = options;
    public DateTimeOffset CreatedAt { get; } = createdAt;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public GenerationJobStatus Status { get; set; } = GenerationJobStatus.Queued;
    public GenerationProgress Progress { get; set; } = new(0, options.Iterations);
    public string? ErrorMessage { get; set; }
    public byte[]? PngBytes { get; set; }
    public CancellationTokenSource CancellationTokenSource { get; } = new();

    public GenerationJobSnapshot CreateSnapshot()
        => new GenerationJobSnapshot(Id, Status, CreatedAt, StartedAt, FinishedAt, Progress, ErrorMessage);
    
}