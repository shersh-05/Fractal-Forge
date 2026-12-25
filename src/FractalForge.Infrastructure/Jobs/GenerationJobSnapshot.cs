using FractalForge.Core.Generation;

namespace FractalForge.Infrastructure.Jobs;

public sealed record GenerationJobSnapshot(
    Guid Id,
    GenerationJobStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    GenerationProgress Progress,
    string? ErrorMessage);