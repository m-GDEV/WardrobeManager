using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Account;

public record LogInRequest(
    [Required, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password,
    bool UseCookie);

public static class LogIn
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPost("/login", Handle).AllowAnonymous()
        .Produces<AccessTokenResponse>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status429TooManyRequests);

    private static async Task<IResult> Handle(LogInRequest request, UserManager<User> users, SignInManager<User> logins)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        var result = user is null
            ? SignInResult.Failed
            : await logins.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            return Results.Problem("Too many wrong passwords. Try again in 5 minutes.", statusCode: StatusCodes.Status429TooManyRequests);
        if (!result.Succeeded)
            return Results.Problem("The email or password is wrong.", statusCode: StatusCodes.Status401Unauthorized);

        return Results.SignIn(
            await logins.CreateUserPrincipalAsync(user!),
            new AuthenticationProperties { IsPersistent = true },
            request.UseCookie ? Login.Cookie : Login.Token);
    }
}
