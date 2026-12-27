using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

public record SetTypeRequest([Required, MinLength(1), MaxLength(SortItems.MaxItems)] Guid[] ItemIds, [Required] Guid? CategoryId);

/// <summary>Takes items off the To review list, or puts them back on if something is still missing.</summary>
public record MarkCompleteRequest([Required, MinLength(1), MaxLength(SortItems.MaxItems)] Guid[] ItemIds, [Required] bool? IsComplete);

/// <summary>Changes many items at once: all of them, or none.</summary>
public static class SortItems
{
    public const int MaxItems = 500;

    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPut("/items/type", SetType).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem();
        api.MapPut("/items/complete", MarkComplete).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem();
    }

    private static async Task<IResult> SetType(SetTypeRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.UserId == userId))
            return Refuse(nameof(request.CategoryId), "This type doesn't exist any more. Choose another one.");
        if (await FindAsync(db, userId, request.ItemIds) is not { } items) return WrongItems();

        foreach (var item in items) item.CategoryId = request.CategoryId;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> MarkComplete(MarkCompleteRequest request, ClaimsPrincipal login, AppDb db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await FindAsync(db, login.GetUserId(), request.ItemIds) is not { } items) return WrongItems();

        foreach (var item in items) item.IsMarkedComplete = request.IsComplete!.Value;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<Item[]?> FindAsync(AppDb db, Guid userId, Guid[] ids)
    {
        var items = await db.Items.Where(i => i.UserId == userId && ids.Contains(i.Id)).ToArrayAsync();
        return items.Length == ids.Distinct().Count() ? items : null;
    }

    private static IResult WrongItems() => Refuse(nameof(SetTypeRequest.ItemIds), "One of these items doesn't exist any more. Reload the list.");

    private static IResult Refuse(string field, string reason) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [reason] });
}
