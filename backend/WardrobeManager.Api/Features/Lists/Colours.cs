using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Lists;

public record SaveColourRequest([Required, MaxLength(Colour.NameMaxLength)] string Name, [Required, RegularExpression("#[0-9a-fA-F]{6}", ErrorMessage = "Use a colour code such as #1f2a44.")] string Hex);

public static class Colours
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/colours", Add).Produces<Created>().ProducesValidationProblem();
        api.MapPut("/colours/{id:guid}", Change).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/colours/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Add(SaveColourRequest request, ClaimsPrincipal login, AppDb db)
    {
        var colour = new Colour { Id = Guid.NewGuid(), UserId = login.GetUserId(), Name = request.Name.Trim(), Hex = request.Hex.ToLowerInvariant() };
        if (await IsTakenAsync(db, colour, colour.Name)) return Answers.NameTaken("colour");

        db.Colours.Add(colour);
        await db.SaveChangesAsync();
        return Results.Ok(new Created(colour.Id));
    }

    private static async Task<IResult> Change(Guid id, SaveColourRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        if (await db.Colours.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } colour) return Results.NotFound();

        var name = request.Name.Trim();
        if (await IsTakenAsync(db, colour, name)) return Answers.NameTaken("colour");

        colour.Name = name;
        colour.Hex = request.Hex.ToLowerInvariant();
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    /// <summary>Its items get the replacement, or just lose this colour.</summary>
    private static async Task<IResult> Delete(Guid id, Guid? replacementId, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Colours.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } colour) return Results.NotFound();

        if (replacementId is { } replacement)
        {
            if (replacement == id || !await db.Colours.AnyAsync(c => c.Id == replacement && c.UserId == userId)) return Answers.WrongReplacement();

            // Items that already have the new one stay as they are.
            var itemIds = await db.ItemColours.Where(i => i.ColourId == id && !db.ItemColours.Any(other => other.ItemId == i.ItemId && other.ColourId == replacement))
                .Select(i => i.ItemId).ToArrayAsync();
            db.ItemColours.AddRange(itemIds.Select(itemId => new ItemColour { ItemId = itemId, ColourId = replacement, UserId = userId }));
        }

        db.Colours.Remove(colour);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static Task<bool> IsTakenAsync(AppDb db, Colour colour, string name) =>
        db.Colours.AnyAsync(c => c.UserId == colour.UserId && c.Name == name && c.Id != colour.Id);
}
