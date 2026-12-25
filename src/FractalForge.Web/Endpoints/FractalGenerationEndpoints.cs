
using FractalForge.Infrastructure.Jobs;
using FractalForge.Web.Models;

namespace FractalForge.Web.Endpoints;

public static class FractalGenerationEndpoints
{
    public static IEndpointRouteBuilder MapFractalGenerationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/generations");

        group.MapPost("/", StartGeneration);

        group.MapGet("/{id:guid}", GetStatus);

        group.MapPost("/{id:guid}/cancel", CancelGeneration);

        group.MapGet("/{id:guid}/png", GetPng);

        return endpoints;
    }

    private static IResult StartGeneration(GenerationRequest? request, GenerationJobManager jobManager)
    {
        if (request is null)
            return Results.BadRequest(new { error = "Generation request body is required." });

        try
        {
            var options = request.ToGenerationOptions();
            var jobId = jobManager.Enqueue(options);

            return Results.Accepted( $"/api/generations/{jobId}", new StartGenerationResponse(jobId));
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(new { error = exception.Message });
        }
        catch (InvalidOperationException)
        {
            return Results.Conflict(new { error = "The generation queue is full. Try again later." });
        }
    }

    private static IResult GetStatus(Guid id, GenerationJobManager jobManager)
    {
        var snapshot = jobManager.GetSnapshot(id);

        return snapshot is null 
            ? Results.NotFound(new { error = "Generation job was not found." }) 
            : Results.Ok(GenerationStatusResponse.FromSnapshot(snapshot));
    }

    private static IResult CancelGeneration(Guid id, GenerationJobManager jobManager)
    {
        var snapshot = jobManager.GetSnapshot(id);

        if (snapshot is null)
            return Results.NotFound(new { error = "Generation job was not found." });

        return !jobManager.Cancel(id) 
            ? Results.Conflict(new { error = "Generation job cannot be cancelled." }) 
            : Results.NoContent();
    }

    private static IResult GetPng(Guid id, GenerationJobManager jobManager)
    {
        if (jobManager.TryGetPng(id, out var pngBytes) && pngBytes is not null)
            return Results.File(pngBytes, contentType: "image/png", fileDownloadName: $"fractal-{id}.png");

        var snapshot = jobManager.GetSnapshot(id);

        return snapshot is null
            ? Results.NotFound(new { error = "Generation job was not found." }) 
            : Results.Conflict(new { error = "PNG image is not available yet." });

    }
}