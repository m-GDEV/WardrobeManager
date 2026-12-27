using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Account;

public record SetUpRequest(
    [Required, MaxLength(User.NameMaxLength)] string Name,
    [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password);

public record SetUpStatus(bool IsNeeded);

/// <summary>The first visitor creates the only account. After that there is no way to sign up.</summary>
public static class SetUp
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/setup", Status).AllowAnonymous();
        api.MapPost("/setup", Create).AllowAnonymous()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<SetUpStatus> Status(AppDb db, CancellationToken stop) =>
        new(!await db.Users.AnyAsync(stop));

    private static async Task<IResult> Create(SetUpRequest request, AppDb db, UserManager<User> users, TimeProvider time)
    {
        // SQLite lets one transaction write at a time, so a second setup waits here and then finds the account.
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Users.AnyAsync())
            return Results.Problem("This server already has an account.", statusCode: StatusCodes.Status409Conflict);

        var email = request.Email.Trim();
        var user = new User { Name = request.Name.Trim(), Email = email, UserName = email, CreatedAt = time.GetUtcNow().UtcDateTime };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Results.ValidationProblem(result.Errors.ToDictionary(e => e.Code, e => new[] { e.Description }));

        StartingLists.Add(db, user.Id, time.GetUtcNow());
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }
}
