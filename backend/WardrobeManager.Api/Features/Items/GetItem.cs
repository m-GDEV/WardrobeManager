using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>Width and Height are the original's.</summary>
public record PhotoSummary(Guid Id, int Width, int Height, BackgroundRemovalStatus Background);

/// <summary>
/// Everything about one item. The first photo is the main one. DeletedAt is set while it's in Recently deleted. Outfits is how many outfits it's in,
/// and Days how many days have it in a plan, past or future. A day counts as worn once it's over. Two outfits with it on one day are one time.
/// </summary>
public record ItemDetails(
    Guid Id, DateTime CreatedAt, DateTime? DeletedAt, bool IsFavourite, string? Name, Guid? CategoryId, string? Size, string? Notes,
    Guid[] ColourIds, Guid[] SeasonIds, PhotoSummary[] Photos, int Outfits, int Days, int TimesWorn, DateOnly? LastWorn, OwnershipStatus Ownership);

public static class GetItem
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/items/{id:guid}", async (Guid id, DateOnly? today, ClaimsPrincipal login, AppDb db, TimeProvider time, CancellationToken stop) =>
                await Describe(db.Items.Where(i => i.Id == id && i.UserId == login.GetUserId()), db, today, time).SingleOrDefaultAsync(stop) is { } item ? Results.Ok(item) : Results.NotFound())
            .Produces<ItemDetails>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        // The whole closet at once, so the phone can keep a copy for when there is no connection.
        api.MapGet("/items/details", (DateOnly? today, ClaimsPrincipal login, AppDb db, TimeProvider time, CancellationToken stop) =>
                Describe(db.Items.Where(i => i.UserId == login.GetUserId() && i.DeletedAt == null && i.Ownership == OwnershipStatus.Owned).OrderBy(i => i.Id), db, today, time).ToArrayAsync(stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static IQueryable<ItemDetails> Describe(IQueryable<Item> items, AppDb db, DateOnly? today, TimeProvider time)
    {
        // The app sends its own date, because a day ends by the user's clock and not the server's.
        var now = today ?? DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return items.Select(i => new ItemDetails(i.Id, i.CreatedAt, i.DeletedAt, i.IsFavourite, i.Name, i.CategoryId, i.Size, i.Notes,
                i.Colours.Select(c => c.ColourId).ToArray(), i.Seasons.Select(s => s.SeasonId).ToArray(),
                i.Photos.OrderBy(p => p.SortOrder).Select(p => new PhotoSummary(p.Id, p.Width, p.Height, p.Background)).ToArray(),
                db.OutfitItems.Count(o => o.ItemId == i.Id),
                db.PlannedOutfits.Where(p => p.Items.Any(x => x.ItemId == i.Id)).Select(p => p.Date).Distinct().Count(),
                db.PlannedOutfits.Where(p => p.Items.Any(x => x.ItemId == i.Id) && p.Date < now && !p.IsSkipped).Select(p => p.Date).Distinct().Count(),
                db.PlannedOutfits.Where(p => p.Items.Any(x => x.ItemId == i.Id) && p.Date < now && !p.IsSkipped).Max(p => (DateOnly?)p.Date),
                i.Ownership))
            .AsSplitQuery();
    }
}
