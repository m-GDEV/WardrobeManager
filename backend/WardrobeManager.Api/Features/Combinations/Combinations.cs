using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Combinations;

/// <summary>Clothes that go well together. The ids can include items in Recently deleted.</summary>
public record Combination(Guid Id, Guid[] ItemIds);

public record SaveCombinationRequest([Required, MinLength(PreferredCombination.MinItems), MaxLength(Outfit.MaxItems)] Guid[] ItemIds);

public static class Combinations
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/combinations", (ClaimsPrincipal login, AppDb db, CancellationToken stop) =>
        {
            var userId = login.GetUserId();
            return db.PreferredCombinations.Where(c => c.UserId == userId).OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id)
                .Select(c => new Combination(c.Id, c.Items.Select(i => i.ItemId).ToArray())).ToArrayAsync(stop);
        }).ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapPost("/combinations", Create).Produces<Combination>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapDelete("/combinations/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Create(SaveCombinationRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var userId = login.GetUserId();
        Guid[] itemIds = [.. request.ItemIds.Distinct()];
        if (itemIds.Length < PreferredCombination.MinItems) return Refuse("Choose at least two items.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Items.CountAsync(i => i.UserId == userId && i.DeletedAt == null && i.Ownership == OwnershipStatus.Owned && itemIds.Contains(i.Id)) != itemIds.Length)
            return Refuse("One of these items isn't in your closet any more. Choose another one.");
        // Saving the same items again changes nothing.
        var same = await db.PreferredCombinations.Where(c => c.UserId == userId && c.Items.Count == itemIds.Length && c.Items.All(i => itemIds.Contains(i.ItemId)))
            .Select(c => (Guid?)c.Id).FirstOrDefaultAsync();
        if (same is { } id) return Results.Ok(new Combination(id, itemIds));

        var combination = new PreferredCombination { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow().UtcDateTime };
        combination.Items.AddRange(itemIds.Select(i => new PreferredCombinationItem { ItemId = i, UserId = userId }));
        db.PreferredCombinations.Add(combination);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(new Combination(combination.Id, itemIds));
    }

    private static async Task<IResult> Delete(Guid id, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        return await db.PreferredCombinations.Where(c => c.Id == id && c.UserId == userId).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static IResult Refuse(string reason) => Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(SaveCombinationRequest.ItemIds)] = [reason] });
}
