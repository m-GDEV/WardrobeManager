using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Account;

public record Me(string Name, string Email);

public static class GetMe
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/me", Handle)
        .Produces<Me>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> Handle(ClaimsPrincipal login, UserManager<User> users) =>
        await users.GetUserAsync(login) is { } user ? Results.Ok(new Me(user.Name, user.Email!)) : Results.Unauthorized();
}
