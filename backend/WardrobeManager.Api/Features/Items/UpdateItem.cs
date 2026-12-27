using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Lists;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Items;

/// <summary>Replaces all details of an item. What's empty here gets emptied.</summary>
public record UpdateItemRequest(
    [MaxLength(Item.NameMaxLength)] string? Name,
    Guid? CategoryId,
    [MaxLength(Item.SizeMaxLength)] string? Size,
    [MaxLength(Item.NotesMaxLength)] string? Notes,
    [Required, MaxLength(50)] Guid[] ColourIds,
    [Required, MaxLength(50)] Guid[] SeasonIds);

public static class UpdateItem
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/items/{id:guid}", Handle)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, UpdateItemRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var item = await db.Items.Include(i => i.Colours).Include(i => i.Seasons).AsSplitQuery().SingleOrDefaultAsync(i => i.Id == id && i.UserId == userId);
        if (item is null) return Results.NotFound();

        Guid[] colourIds = [.. request.ColourIds.Distinct()], seasonIds = [.. request.SeasonIds.Distinct()];
        if (request.CategoryId is { } categoryId && !await db.Categories.AnyAsync(c => c.Id == categoryId && c.UserId == userId))
            return Refuse(nameof(request.CategoryId), "This type doesn't exist any more. Choose another one.");
        if (await db.Colours.CountAsync(c => c.UserId == userId && colourIds.Contains(c.Id)) != colourIds.Length)
            return Refuse(nameof(request.ColourIds), "One of these colours doesn't exist any more. Choose again.");
        if (await db.Seasons.CountAsync(s => s.UserId == userId && seasonIds.Contains(s.Id)) != seasonIds.Length)
            return Refuse(nameof(request.SeasonIds), "One of these seasons doesn't exist any more. Choose again.");

        item.Name = Clean(request.Name);
        item.CategoryId = request.CategoryId;
        item.Size = Clean(request.Size) is { } size ? await Sizes.FindOrAddAsync(db, userId, size, time) : null;
        item.Notes = Clean(request.Notes);
        item.Colours.RemoveAll(c => !colourIds.Contains(c.ColourId));
        item.Colours.AddRange(colourIds.Except(item.Colours.Select(c => c.ColourId)).ToArray().Select(c => new ItemColour { ColourId = c, UserId = userId }));
        item.Seasons.RemoveAll(s => !seasonIds.Contains(s.SeasonId));
        item.Seasons.AddRange(seasonIds.Except(item.Seasons.Select(s => s.SeasonId)).ToArray().Select(s => new ItemSeason { SeasonId = s, UserId = userId }));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static IResult Refuse(string field, string reason) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [reason] });
}
