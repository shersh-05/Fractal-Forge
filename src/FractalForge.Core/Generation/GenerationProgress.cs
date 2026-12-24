namespace FractalForge.Core.Generation;

public record GenerationProgress
{
    public long CompletedIterations { get; }
    public long TotalIterations { get; }

    public double Percentage => CompletedIterations * 100.0 / TotalIterations;
    public bool IsCompleted => CompletedIterations == TotalIterations;

    public GenerationProgress(long completedIterations, long totalIterations)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalIterations);

        if (completedIterations < 0 || completedIterations > totalIterations)
            throw new ArgumentOutOfRangeException(
                nameof(completedIterations), "Completed iterations must be between zero and total iterations.");

        CompletedIterations = completedIterations;
        TotalIterations = totalIterations;
    }
}
