using FractalForge.Infrastructure.Jobs;

namespace FractalForge.Web.Models;

public sealed record StartGenerationResponse(Guid Id);

public sealed record GenerationStatusResponse(
    Guid Id,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    long CompletedIterations,
    long TotalIterations,
    double ProgressPercentage,
    string? ErrorMessage)
{
    public static GenerationStatusResponse FromSnapshot(GenerationJobSnapshot snapshot)
    {
        var percentage = snapshot.Progress.TotalIterations > 0
            ? 100.0 * snapshot.Progress.CompletedIterations / snapshot.Progress.TotalIterations
            : 0.0;

        return new GenerationStatusResponse(
            snapshot.Id,
            snapshot.Status.ToString(),
            snapshot.CreatedAt,
            snapshot.StartedAt,
            snapshot.FinishedAt,
            snapshot.Progress.CompletedIterations,
            snapshot.Progress.TotalIterations,
            percentage,
            snapshot.ErrorMessage);
    }
}