using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>An item with its main photo. Width and Height are the original's. NeedsReview means something other than the name or the notes is empty, and the user didn't mark it as complete.</summary>
public record ItemSummary(
    Guid Id, Guid PhotoId, int Width, int Height, DateTime CreatedAt, string? Name, Guid? CategoryId, string? Size, Guid[] ColourIds, Guid[] SeasonIds,
    bool IsFavourite, DateTime? DeletedAt, bool NeedsReview, BackgroundRemovalStatus Background);

public static class GetItems
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/items", (ClaimsPrincipal login, AppDb db, CancellationToken stop) => FindAsync(login, db, i => i.DeletedAt == null && i.Ownership == OwnershipStatus.Owned, stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapGet("/items/deleted", (ClaimsPrincipal login, AppDb db, CancellationToken stop) => FindAsync(login, db, i => i.DeletedAt != null, stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        // What the user is still thinking of buying.
        api.MapGet("/items/considering", (ClaimsPrincipal login, AppDb db, CancellationToken stop) => FindAsync(login, db, i => i.DeletedAt == null && i.Ownership == OwnershipStatus.Considering, stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static Task<ItemSummary[]> FindAsync(ClaimsPrincipal login, AppDb db, Expression<Func<Item, bool>> which, CancellationToken stop)
    {
        var userId = login.GetUserId();
        return Summarise(db.Items.Where(i => i.UserId == userId).Where(which)
                // DeletedAt is empty for all items in the closet, so it only sorts the deleted ones.
                .OrderByDescending(i => i.DeletedAt).ThenByDescending(i => i.CreatedAt).ThenBy(i => i.Id))
            .AsSplitQuery().ToArrayAsync(stop);
    }

    internal static IQueryable<ItemSummary> Summarise(IQueryable<Item> items) =>
        from item in items
        from photo in item.Photos.OrderBy(p => p.SortOrder).Take(1)
        select new ItemSummary(item.Id, photo.Id, photo.Width, photo.Height, item.CreatedAt, item.Name, item.CategoryId, item.Size,
            item.Colours.Select(c => c.ColourId).ToArray(), item.Seasons.Select(s => s.SeasonId).ToArray(), item.IsFavourite, item.DeletedAt,
            // The name and the notes are left out on purpose. Most clothes don't need any.
            !item.IsMarkedComplete && (item.CategoryId == null || item.Size == null || item.Colours.Count == 0 || item.Seasons.Count == 0), photo.Background);
}
