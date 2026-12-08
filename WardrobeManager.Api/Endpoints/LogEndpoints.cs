using AutoMapper;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;

namespace WardrobeManager.Api.Endpoints;

public static class LogEndpoints
{
    public static void MapLogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/logs").RequireAuthorization();

        group.MapGet("/exceptions", GetExceptionLogsAsync);
    }

    public static async Task<IResult> GetExceptionLogsAsync(
        ILoggingService loggingService, IMapper mapper)
    {
        var logs = await loggingService.GetRecentExceptionsAsync();
        return Results.Ok(mapper.Map<List<LogDTO>>(logs));
    }
}
