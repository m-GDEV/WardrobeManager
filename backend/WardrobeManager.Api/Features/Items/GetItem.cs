using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>Width and Height are the original's.</summary>
public record PhotoSummary(Guid Id, int Width, int Height, BackgroundRemovalStatus Background);

/// <summary>Everything about one item. The first photo is the main one. DeletedAt is set while it's in Recently deleted. Outfits is how many outfits it's in.</summary>
public record ItemDetails(
    Guid Id, DateTime CreatedAt, DateTime? DeletedAt, bool IsFavourite, string? Name, Guid? CategoryId, string? Size, string? Notes,
    Guid[] ColourIds, Guid[] SeasonIds, PhotoSummary[] Photos, int Outfits);

public static class GetItem
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/items/{id:guid}", Handle)
        .Produces<ItemDetails>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ClaimsPrincipal login, AppDb db, CancellationToken stop)
    {
        var userId = login.GetUserId();
        var item = await db.Items.Where(i => i.Id == id && i.UserId == userId)
            .Select(i => new ItemDetails(i.Id, i.CreatedAt, i.DeletedAt, i.IsFavourite, i.Name, i.CategoryId, i.Size, i.Notes,
                i.Colours.Select(c => c.ColourId).ToArray(), i.Seasons.Select(s => s.SeasonId).ToArray(),
                i.Photos.OrderBy(p => p.SortOrder).Select(p => new PhotoSummary(p.Id, p.Width, p.Height, p.Background)).ToArray(),
                db.OutfitItems.Count(o => o.ItemId == i.Id)))
            .AsSplitQuery().SingleOrDefaultAsync(stop);
        return item is null ? Results.NotFound() : Results.Ok(item);
    }
}
