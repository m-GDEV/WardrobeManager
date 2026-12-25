using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Account;

public record RefreshLoginRequest([Required, MaxLength(4096)] string RefreshToken);

/// <summary>Gives the phone app new tokens. Each new refresh token is valid for another 90 days.</summary>
public static class RefreshLogin
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPost("/refresh", Handle).AllowAnonymous()
        .Produces<AccessTokenResponse>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> Handle(
        RefreshLoginRequest request, SignInManager<User> logins, IOptionsMonitor<BearerTokenOptions> options, TimeProvider time)
    {
        var ticket = options.Get(Login.Token).RefreshTokenProtector.Unprotect(request.RefreshToken);

        // The security stamp changes with the password, which ends older logins.
        if (ticket?.Properties.ExpiresUtc is not { } expires
            || time.GetUtcNow() >= expires
            || await logins.ValidateSecurityStampAsync(ticket.Principal) is not { } user)
            return Results.Unauthorized();

        return Results.SignIn(await logins.CreateUserPrincipalAsync(user), authenticationScheme: Login.Token);
    }
}
