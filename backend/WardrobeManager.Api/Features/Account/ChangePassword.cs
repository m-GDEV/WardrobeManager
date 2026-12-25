using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Account;

public record ChangePasswordRequest(
    [Required, MaxLength(128)] string CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

/// <summary>Logs out every other device. This one gets a new login in the answer.</summary>
public static class ChangePassword
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/me/password", Handle)
        .Produces<AccessTokenResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status429TooManyRequests);

    private static async Task<IResult> Handle(
        ChangePasswordRequest request, HttpRequest http, ClaimsPrincipal login, UserManager<User> users, SignInManager<User> logins)
    {
        if (await users.GetUserAsync(login) is not { } user) return Results.Unauthorized();

        // Counts wrong passwords like the login does, so an open laptop can't be used to guess it.
        var check = await logins.CheckPasswordSignInAsync(user, request.CurrentPassword, lockoutOnFailure: true);
        if (check.IsLockedOut)
            return Results.Problem("Too many wrong passwords. Try again in 5 minutes.", statusCode: StatusCodes.Status429TooManyRequests);
        if (!check.Succeeded)
            return Refuse(nameof(request.CurrentPassword), "This isn't your current password.");

        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return Refuse(nameof(request.NewPassword), result.Errors.First().Description);

        return Results.SignIn(
            await logins.CreateUserPrincipalAsync(user),
            new AuthenticationProperties { IsPersistent = true },
            Login.SchemeOf(http));
    }

    private static IResult Refuse(string field, string reason) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [reason] });
}
