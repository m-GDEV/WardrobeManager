using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Lists;

public record SaveSizeRequest([Required, MaxLength(Item.SizeMaxLength)] string Name);

public static class Sizes
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/sizes", Add).Produces<Created>().ProducesValidationProblem();
        api.MapPut("/sizes/{id:guid}", Change).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/sizes/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>The size the way it's written in the list. One that isn't there yet gets added, because older apps let people type anything.</summary>
    public static async Task<string> FindOrAddAsync(AppDb db, Guid userId, string name, TimeProvider time)
    {
        if (await db.Sizes.SingleOrDefaultAsync(s => s.UserId == userId && s.Name == name) is { } known) return known.Name;
        db.Sizes.Add(new Size { Id = Guid.CreateVersion7(time.GetUtcNow()), UserId = userId, Name = name });
        return name;
    }

    private static async Task<IResult> Add(SaveSizeRequest request, ClaimsPrincipal login, AppDb db, TimeProvider time)
    {
        var size = new Size { Id = Guid.CreateVersion7(time.GetUtcNow()), UserId = login.GetUserId(), Name = request.Name.Trim() };
        if (await IsTakenAsync(db, size, size.Name)) return Answers.NameTaken("size");

        db.Sizes.Add(size);
        await db.SaveChangesAsync();
        return Results.Ok(new Created(size.Id));
    }

    private static async Task<IResult> Change(Guid id, SaveSizeRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Sizes.SingleOrDefaultAsync(s => s.Id == id && s.UserId == userId) is not { } size) return Results.NotFound();

        var name = request.Name.Trim();
        if (await IsTakenAsync(db, size, name)) return Answers.NameTaken("size");

        await GiveItemsAsync(db, size, name);
        size.Name = name;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    /// <summary>Its items get the replacement, or have no size any more.</summary>
    private static async Task<IResult> Delete(Guid id, Guid? replacementId, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Sizes.SingleOrDefaultAsync(s => s.Id == id && s.UserId == userId) is not { } size) return Results.NotFound();

        string? replacement = null;
        if (replacementId is { } other)
        {
            replacement = await db.Sizes.Where(s => s.Id == other && s.Id != id && s.UserId == userId).Select(s => s.Name).SingleOrDefaultAsync();
            if (replacement is null) return Answers.WrongReplacement();
        }

        await GiveItemsAsync(db, size, replacement);
        db.Sizes.Remove(size);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static Task GiveItemsAsync(AppDb db, Size size, string? name) =>
        db.Items.Where(i => i.UserId == size.UserId && i.Size == size.Name).ExecuteUpdateAsync(set => set.SetProperty(i => i.Size, name));

    private static Task<bool> IsTakenAsync(AppDb db, Size size, string name) =>
        db.Sizes.AnyAsync(s => s.UserId == size.UserId && s.Name == name && s.Id != size.Id);
}
