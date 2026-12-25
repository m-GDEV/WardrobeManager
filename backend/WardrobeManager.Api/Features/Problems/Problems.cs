using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Problems;

public record Problem(Guid Id, DateTime CreatedAt, LogSeverity Severity, LogOrigin Origin, string Message, string? Details);

public record ReportProblemRequest(
    [Required] LogSeverity? Severity,
    [Required, MaxLength(LogEntry.MessageMaxLength)] string Message,
    [MaxLength(LogEntry.DetailsMaxLength)] string? Details);

public static class Problems
{
    private const int Shown = 200;

    public static void Map(IEndpointRouteBuilder api)
    {
        // Includes the server's own problems. With one account per server, they all belong to the person who is asking.
        api.MapGet("/problems", (AppDb db, CancellationToken stop) => db.LogEntries.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id).Take(Shown)
                .Select(e => new Problem(e.Id, e.CreatedAt, e.Severity, e.Origin, e.Message, e.Details)).ToArrayAsync(stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapPost("/problems", Report).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> Report(ReportProblemRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        await ProblemLog.SaveAsync(db, new LogEntry
        {
            Id = Guid.CreateVersion7(),
            UserId = login.GetUserId(),
            CreatedAt = time.GetUtcNow().UtcDateTime,
            Severity = request.Severity!.Value,
            Origin = LogOrigin.Frontend,
            Message = request.Message.Trim(),
            Details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details,
        });
        return Results.NoContent();
    }
}
