using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Account;

namespace WardrobeManager.Api.Features.Updates;

/// <summary>Newer is empty when this server is up to date, or doesn't know.</summary>
public record ServerUpdate(string Version, Release? Newer);

public record UpdateSettingRequest([Required] bool? CheckForUpdates);

public static class Updates
{
    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/updates", Get).Produces<ServerUpdate>().ProducesProblem(StatusCodes.Status401Unauthorized);
        api.MapPut("/me/updates", ChangeSetting).Produces<Me>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> Get(ClaimsPrincipal login, UserManager<User> users, UpdateCheck updates) =>
        await users.GetUserAsync(login) is { } user
            ? Results.Ok(new ServerUpdate(UpdateCheck.Current.ToString(), user.ChecksForUpdates ? updates.Newer : null))
            : Results.Unauthorized();

    private static async Task<IResult> ChangeSetting(UpdateSettingRequest request, ClaimsPrincipal login, UserManager<User> users, UpdateCheck updates)
    {
        if (await users.GetUserAsync(login) is not { } user) return Results.Unauthorized();
        user.ChecksForUpdates = request.CheckForUpdates!.Value;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
            return Results.Problem("Your account was changed somewhere else at the same moment. Try again.", statusCode: StatusCodes.Status409Conflict);
        if (user.ChecksForUpdates) updates.AskAgain();
        return Results.Ok(Me.From(user));
    }
}
