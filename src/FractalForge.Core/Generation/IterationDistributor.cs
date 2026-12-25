namespace FractalForge.Core.Generation;

public static class IterationDistributor
{
    public static long[] Distribute(long totalIterations, int workerCount)
    {
        if (totalIterations < 0)
            throw new ArgumentOutOfRangeException(nameof(totalIterations), "Total iterations cannot be negative.");

        if (workerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(workerCount), "Worker count must be positive.");

        var iterationsPerWorker = totalIterations / workerCount;
        var remainder = totalIterations % workerCount;

        var distribution = new long[workerCount];

        for (var workerIndex = 0; workerIndex < workerCount; workerIndex++)
            distribution[workerIndex] = iterationsPerWorker + (workerIndex < remainder ? 1 : 0);

        return distribution;
    }
}