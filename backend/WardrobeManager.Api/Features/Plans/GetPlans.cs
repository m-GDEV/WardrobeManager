using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Plans;

/// <summary>Name is the current name of the outfit it was copied from. Items in Recently deleted are still part of it, and have DeletedAt set.</summary>
public record PlanDetails(Guid Id, DateOnly Date, Guid? CopiedFromOutfitId, string? Name, bool IsSkipped, ItemSummary[] Items);

public static class GetPlans
{
    private const int MaxDays = 100;

    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/plans", async (DateOnly from, DateOnly to, ClaimsPrincipal login, AppDb db, CancellationToken stop) =>
                to.DayNumber - from.DayNumber is >= 0 and < MaxDays
                    ? Results.Ok(await FindAsync(db, login.GetUserId(), p => p.Date >= from && p.Date <= to, stop))
                    : Results.Problem($"Ask for 1 to {MaxDays} days.", statusCode: StatusCodes.Status400BadRequest))
            .Produces<PlanDetails[]>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapGet("/plans/{id:guid}", async (Guid id, ClaimsPrincipal login, AppDb db, CancellationToken stop) =>
                await FindAsync(db, login.GetUserId(), p => p.Id == id, stop) is [var plan] ? Results.Ok(plan) : Results.NotFound())
            .Produces<PlanDetails>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>By day, and within a day in the order they were planned.</summary>
    private static async Task<PlanDetails[]> FindAsync(AppDb db, Guid userId, System.Linq.Expressions.Expression<Func<PlannedOutfit, bool>> which, CancellationToken stop)
    {
        // Both queries have to see the same data, otherwise an item could be missing.
        await using var transaction = await db.Database.BeginTransactionAsync(stop);
        var found = db.PlannedOutfits.Where(p => p.UserId == userId).Where(which);
        var plans = await found.AsNoTracking().Include(p => p.Items).Include(p => p.CopiedFromOutfit)
            .OrderBy(p => p.Date).ThenBy(p => p.CreatedAt).ThenBy(p => p.Id).ToArrayAsync(stop);
        var items = await GetItems.Summarise(db.Items.Where(i => i.UserId == userId && found.Any(p => p.Items.Any(x => x.ItemId == i.Id))))
            .AsSplitQuery().ToDictionaryAsync(i => i.Id, stop);
        return [.. plans.Select(p => new PlanDetails(p.Id, p.Date, p.CopiedFromOutfitId, p.CopiedFromOutfit?.Name, p.IsSkipped, [.. p.Items.Select(i => items[i.ItemId])]))];
    }
}
