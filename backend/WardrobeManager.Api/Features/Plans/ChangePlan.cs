using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Plans;

/// <summary>Either a saved outfit, or items that go together only for this day.</summary>
public record PlanOutfitRequest([Required] DateOnly? Date, Guid? OutfitId, [MaxLength(Outfit.MaxItems)] Guid[]? ItemIds);

public record ChangePlanItemsRequest([Required, MinLength(1), MaxLength(Outfit.MaxItems)] Guid[] ItemIds);

public record SkipPlanRequest([Required] bool? IsSkipped);

public record PlannedOutfitId(Guid Id);

public static class ChangePlan
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/plans", Create).Produces<PlannedOutfitId>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapPut("/plans/{id:guid}/items", ChangeItems).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
        api.MapPut("/plans/{id:guid}/skipped", Skip).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/plans/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Create(PlanOutfitRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var userId = login.GetUserId();
        if (request.OutfitId is null == request.ItemIds is not { Length: > 0 }) return Refuse(nameof(request.ItemIds), "Choose an outfit or some items.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.PlannedOutfits.CountAsync(p => p.UserId == userId && p.Date == request.Date) >= PlannedOutfit.MaxPerDay)
            return Refuse(nameof(request.Date), $"A day can have up to {PlannedOutfit.MaxPerDay} outfits.");

        Guid[] itemIds = [.. (request.ItemIds ?? []).Distinct()];
        if (request.OutfitId is { } outfitId)
        {
            itemIds = await db.OutfitItems.Where(i => i.OutfitId == outfitId && i.UserId == userId).Select(i => i.ItemId).ToArrayAsync();
            if (itemIds.Length == 0) return Refuse(nameof(request.OutfitId), "This outfit doesn't exist any more. Choose another one.");
        }
        else if (!await AreInClosetAsync(itemIds, userId, db)) return RefuseItems();

        var plan = new PlannedOutfit { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow().UtcDateTime, Date = request.Date!.Value, CopiedFromOutfitId = request.OutfitId };
        plan.Items.AddRange(itemIds.Select(i => new PlannedOutfitItem { ItemId = i, UserId = userId }));
        db.PlannedOutfits.Add(plan);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Ok(new PlannedOutfitId(plan.Id));
    }

    private static async Task<IResult> ChangeItems(Guid id, ChangePlanItemsRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.PlannedOutfits.Include(p => p.Items).SingleOrDefaultAsync(p => p.Id == id && p.UserId == userId) is not { } plan) return Results.NotFound();

        Guid[] itemIds = [.. request.ItemIds.Distinct()], added = [.. itemIds.Except(plan.Items.Select(i => i.ItemId))];
        // A deleted item can stay, because it may still be restored. It can't be added.
        if (!await AreInClosetAsync(added, userId, db)) return RefuseItems();

        plan.Items.RemoveAll(i => !itemIds.Contains(i.ItemId));
        plan.Items.AddRange(added.Select(i => new PlannedOutfitItem { ItemId = i, UserId = userId }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Skip(Guid id, SkipPlanRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        var changed = await db.PlannedOutfits.Where(p => p.Id == id && p.UserId == userId).ExecuteUpdateAsync(p => p.SetProperty(x => x.IsSkipped, request.IsSkipped!.Value));
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid id, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        return await db.PlannedOutfits.Where(p => p.Id == id && p.UserId == userId).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<bool> AreInClosetAsync(Guid[] ids, Guid userId, AppDb db) =>
        await db.Items.CountAsync(i => i.UserId == userId && i.DeletedAt == null && i.Ownership == OwnershipStatus.Owned && ids.Contains(i.Id)) == ids.Length;

    private static IResult RefuseItems() => Refuse(nameof(PlanOutfitRequest.ItemIds), "One of these items isn't in your closet any more. Choose another one.");

    private static IResult Refuse(string field, string reason) => Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [reason] });
}
