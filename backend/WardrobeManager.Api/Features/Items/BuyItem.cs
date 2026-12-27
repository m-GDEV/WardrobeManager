using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>Moves something the user was thinking of buying to the closet.</summary>
public static class BuyItem
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPost("/items/{id:guid}/bought", Handle)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        var changed = await db.Items.Where(i => i.Id == id && i.UserId == userId && i.DeletedAt == null)
            .ExecuteUpdateAsync(i => i.SetProperty(x => x.Ownership, OwnershipStatus.Owned));
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }
}
