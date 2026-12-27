using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>Deleting moves an item to Recently deleted. It stays there until it's restored or deleted forever.</summary>
public static class DeleteItem
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapDelete("/items/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        api.MapPost("/items/{id:guid}/restore", Restore).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/items/{id:guid}/forever", DeleteForever).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Delete(Guid id, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var userId = login.GetUserId();
        if (await db.Items.SingleOrDefaultAsync(i => i.Id == id && i.UserId == userId) is not { } item) return Results.NotFound();

        item.DeletedAt ??= time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Restore(Guid id, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        var changed = await db.Items.Where(i => i.Id == id && i.UserId == userId).ExecuteUpdateAsync(i => i.SetProperty(x => x.DeletedAt, (DateTime?)null));
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> DeleteForever(Guid id, ClaimsPrincipal login, AppDb db, PhotoStore store)
    {
        var userId = login.GetUserId();
        if (await db.Items.Include(i => i.Photos).SingleOrDefaultAsync(i => i.Id == id && i.UserId == userId) is not { } item) return Results.NotFound();
        if (item.DeletedAt is null)
            return Results.Problem("Only items in Recently deleted can be deleted forever.", statusCode: StatusCodes.Status409Conflict);

        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Items.Remove(item);
        await db.SaveChangesAsync();
        // The database takes the item out of its outfits, plans and combinations. Those with too few items left are no use.
        await db.PlannedOutfits.Where(p => p.UserId == userId && p.Items.Count == 0).ExecuteDeleteAsync();
        await db.Outfits.Where(o => o.UserId == userId && o.Items.Count == 0).ExecuteDeleteAsync();
        await db.PreferredCombinations.Where(c => c.UserId == userId && c.Items.Count < PreferredCombination.MinItems).ExecuteDeleteAsync();
        await transaction.CommitAsync();

        // The files go last. If that fails, they only take up space. The other way around, an item could be left without its photos.
        foreach (var photo in item.Photos) store.Find(photo.Id).Delete();
        return Results.NoContent();
    }
}
