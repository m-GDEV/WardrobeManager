using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Features.Account;

/// <summary>Only the website needs this. The phone app logs out by forgetting its tokens.</summary>
public static class LogOut
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/logout", () => Results.SignOut(authenticationSchemes: [Login.Cookie])).AllowAnonymous();
}
