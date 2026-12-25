namespace FractalForge.Infrastructure.Jobs;

public enum GenerationJobStatus
{
    Queued,
    Running,
    Completed,
    Cancelled,
    Failed
}