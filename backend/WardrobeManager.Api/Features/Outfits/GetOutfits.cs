using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Outfits;

/// <summary>An outfit with its items. Items in Recently deleted are still part of it, and have DeletedAt set.</summary>
public record OutfitDetails(Guid Id, string? Name, DateTime CreatedAt, ItemSummary[] Items);

public static class GetOutfits
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/outfits", (ClaimsPrincipal login, AppDb db, CancellationToken stop) => FindAsync(db, login.GetUserId(), null, stop))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapGet("/outfits/{id:guid}", async (Guid id, ClaimsPrincipal login, AppDb db, CancellationToken stop) =>
                await FindAsync(db, login.GetUserId(), id, stop) is [var outfit] ? Results.Ok(outfit) : Results.NotFound())
            .Produces<OutfitDetails>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>Newest first. Without an id, it finds all of them.</summary>
    private static async Task<OutfitDetails[]> FindAsync(AppDb db, Guid userId, Guid? id, CancellationToken stop)
    {
        // Both queries have to see the same data, otherwise an item could be missing.
        await using var transaction = await db.Database.BeginTransactionAsync(stop);
        var outfits = await db.Outfits.AsNoTracking().Include(o => o.Items).Where(o => o.UserId == userId && (id == null || o.Id == id))
            .OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id).ToArrayAsync(stop);
        var items = await GetItems.Summarise(db.Items.Where(i => i.UserId == userId && db.OutfitItems.Any(o => o.ItemId == i.Id && (id == null || o.OutfitId == id))))
            .AsSplitQuery().ToDictionaryAsync(i => i.Id, stop);
        return [.. outfits.Select(o => new OutfitDetails(o.Id, o.Name, o.CreatedAt, [.. o.Items.Select(i => items[i.ItemId])]))];
    }
}
