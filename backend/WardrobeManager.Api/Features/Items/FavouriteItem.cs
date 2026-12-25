using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

public record FavouriteItemRequest([Required] bool? IsFavourite);

public static class FavouriteItem
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/items/{id:guid}/favourite", Handle)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, FavouriteItemRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        var changed = await db.Items.Where(i => i.Id == id && i.UserId == userId)
            .ExecuteUpdateAsync(i => i.SetProperty(x => x.IsFavourite, request.IsFavourite!.Value));
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }
}
