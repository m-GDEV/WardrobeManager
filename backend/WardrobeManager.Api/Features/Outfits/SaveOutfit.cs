using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Outfits;

/// <summary>Replaces everything about an outfit. The order of the items doesn't matter.</summary>
public record SaveOutfitRequest(
    [MaxLength(Outfit.NameMaxLength)] string? Name,
    [Required, MinLength(1), MaxLength(Outfit.MaxItems)] Guid[] ItemIds);

public record SavedOutfit(Guid Id);

public static class SaveOutfit
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/outfits", Create).Produces<SavedOutfit>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapPut("/outfits/{id:guid}", Update).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/outfits/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Create(SaveOutfitRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var outfit = new Outfit { Id = Guid.CreateVersion7(), UserId = login.GetUserId(), CreatedAt = time.GetUtcNow().UtcDateTime };
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Outfits.Add(outfit);
        if (await ReplaceAsync(outfit, request, db) is { } refusal) return refusal;
        await transaction.CommitAsync();
        return Results.Ok(new SavedOutfit(outfit.Id));
    }

    private static async Task<IResult> Update(Guid id, SaveOutfitRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Outfits.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId) is not { } outfit) return Results.NotFound();
        if (await ReplaceAsync(outfit, request, db) is { } refusal) return refusal;
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid id, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        return await db.Outfits.Where(o => o.Id == id && o.UserId == userId).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult?> ReplaceAsync(Outfit outfit, SaveOutfitRequest request, AppDb db)
    {
        Guid[] ids = [.. request.ItemIds.Distinct()], before = [.. outfit.Items.Select(i => i.ItemId)], added = [.. ids.Except(before)];
        // A deleted item can stay in an outfit, because it may still be restored. It can't be added.
        if (await db.Items.CountAsync(i => i.UserId == outfit.UserId && i.DeletedAt == null && i.Ownership == OwnershipStatus.Owned && added.Contains(i.Id)) != added.Length)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(request.ItemIds)] = ["One of these items isn't in your closet any more. Choose another one."] });
        }

        outfit.Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        outfit.Items.RemoveAll(i => !ids.Contains(i.ItemId));
        outfit.Items.AddRange(added.Select(i => new OutfitItem { ItemId = i, UserId = outfit.UserId }));
        await db.SaveChangesAsync();
        return null;
    }
}
