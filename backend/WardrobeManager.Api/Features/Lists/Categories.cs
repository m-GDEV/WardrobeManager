using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Lists;

public record AddCategoryRequest([Required] ClothingGroup? Group, [Required, MaxLength(Category.NameMaxLength)] string Name);

public record RenameCategoryRequest([Required, MaxLength(Category.NameMaxLength)] string Name);

public static class Categories
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapPost("/categories", Add).Produces<Created>().ProducesValidationProblem();
        api.MapPut("/categories/{id:guid}", Rename).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        api.MapDelete("/categories/{id:guid}", Delete).Produces(StatusCodes.Status204NoContent).ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Add(AddCategoryRequest request, ClaimsPrincipal login, AppDb db)
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = login.GetUserId(), ClothingGroup = request.Group!.Value, Name = request.Name.Trim() };
        if (await IsTakenAsync(db, category, category.Name)) return Answers.NameTaken("type");

        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return Results.Ok(new Created(category.Id));
    }

    private static async Task<IResult> Rename(Guid id, RenameCategoryRequest request, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        if (await db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } category) return Results.NotFound();

        var name = request.Name.Trim();
        if (await IsTakenAsync(db, category, name)) return Answers.NameTaken("type");

        category.Name = name;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    /// <summary>Its items move to the replacement, or to the default type of the same group.</summary>
    private static async Task<IResult> Delete(Guid id, Guid? replacementId, ClaimsPrincipal login, AppDb db)
    {
        var userId = login.GetUserId();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId) is not { } category) return Results.NotFound();
        if (category.IsDefaultForGroup)
            return Results.Problem("Every group needs this type. You can rename it.", statusCode: StatusCodes.Status400BadRequest);

        var target = await db.Categories.SingleOrDefaultAsync(c => c.UserId == userId && c.Id != id
            && (replacementId == null ? c.ClothingGroup == category.ClothingGroup && c.IsDefaultForGroup : c.Id == replacementId));
        if (target is null) return Answers.WrongReplacement();

        await db.Items.Where(i => i.CategoryId == id).ExecuteUpdateAsync(i => i.SetProperty(x => x.CategoryId, target.Id));
        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static Task<bool> IsTakenAsync(AppDb db, Category category, string name) =>
        db.Categories.AnyAsync(c => c.UserId == category.UserId && c.ClothingGroup == category.ClothingGroup && c.Name == name && c.Id != category.Id);
}
