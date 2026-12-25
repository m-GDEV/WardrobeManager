using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Photos;

/// <summary>All photos of the item in their new order. The first one becomes the main photo.</summary>
public record ArrangePhotosRequest([Required, MinLength(1), MaxLength(Item.MaxPhotos)] Guid[] PhotoIds);

public static class ArrangePhotos
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPut("/items/{id:guid}/photos", Arrange).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/photos/{photoId:guid}", Delete).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Arrange(Guid id, ArrangePhotosRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var photos = await db.ItemPhotos.Where(p => p.ItemId == id && p.UserId == userId).ToArrayAsync();
        if (photos.Length == 0) return Results.NotFound();
        if (!photos.Select(p => p.Id).Order().SequenceEqual(request.PhotoIds.Order()))
            return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(request.PhotoIds)] = ["The photos of this item have changed. Open it again."] });

        foreach (var photo in photos) photo.SortOrder = Array.IndexOf(request.PhotoIds, photo.Id);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid photoId, ClaimsPrincipal login, AppDb db, PhotoStore store)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.ItemPhotos.SingleOrDefaultAsync(p => p.Id == photoId && p.UserId == userId) is not { } photo) return Results.NotFound();
        if (!await db.ItemPhotos.AnyAsync(p => p.ItemId == photo.ItemId && p.Id != photoId))
            return Results.Problem("An item needs at least one photo. Add another one first.", statusCode: StatusCodes.Status409Conflict);

        db.ItemPhotos.Remove(photo);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        store.Find(photoId).Delete();
        return Results.NoContent();
    }
}
