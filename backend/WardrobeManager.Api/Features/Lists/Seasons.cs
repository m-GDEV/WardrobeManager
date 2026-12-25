using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Lists;

public record SaveSeasonRequest([Required, MaxLength(Season.NameMaxLength)] string Name);

public static class Seasons
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/seasons", Add).Produces<Created>().ProducesValidationProblem();
        api.MapPut("/seasons/{id:guid}", Change).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/seasons/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Add(SaveSeasonRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var season = new Season { Id = Guid.CreateVersion7(time.GetUtcNow()), UserId = login.GetUserId(), Name = request.Name.Trim() };
        if (await IsTakenAsync(db, season, season.Name)) return Answers.NameTaken("season");

        db.Seasons.Add(season);
        await db.SaveChangesAsync();
        return Results.Ok(new Created(season.Id));
    }

    private static async Task<IResult> Change(Guid id, SaveSeasonRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        if (await db.Seasons.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } season) return Results.NotFound();

        var name = request.Name.Trim();
        if (await IsTakenAsync(db, season, name)) return Answers.NameTaken("season");

        season.Name = name;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    /// <summary>Its items get the replacement, or just lose this season.</summary>
    private static async Task<IResult> Delete(Guid id, Guid? replacementId, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Seasons.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } season) return Results.NotFound();

        if (replacementId is { } replacement)
        {
            if (replacement == id || !await db.Seasons.AnyAsync(c => c.Id == replacement && c.UserId == userId)) return Answers.WrongReplacement();

            // Items that already have the new one stay as they are.
            var itemIds = await db.ItemSeasons.Where(i => i.SeasonId == id && !db.ItemSeasons.Any(other => other.ItemId == i.ItemId && other.SeasonId == replacement))
                .Select(i => i.ItemId).ToArrayAsync();
            db.ItemSeasons.AddRange(itemIds.Select(itemId => new ItemSeason { ItemId = itemId, SeasonId = replacement, UserId = userId }));
        }

        db.Seasons.Remove(season);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static Task<bool> IsTakenAsync(AppDb db, Season season, string name) =>
        db.Seasons.AnyAsync(c => c.UserId == season.UserId && c.Name == name && c.Id != season.Id);
}
