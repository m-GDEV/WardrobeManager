using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Account;

/// <summary>Kept with the account, so the tutorial doesn't come back on every new device.</summary>
public static class FinishTutorial
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPost("/me/tutorial", Handle)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> Handle(ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(set => set.SetProperty(u => u.HasSeenTutorial, true));
        return Results.NoContent();
    }
}
