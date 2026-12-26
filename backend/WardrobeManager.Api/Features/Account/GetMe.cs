using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Account;

public record Me(string Name, string Email, bool RemoveBackgroundsByDefault, bool ChecksForUpdates, bool HasSeenTutorial)
{
    public static Me From(User user) => new(user.Name, user.Email!, user.RemoveBackgroundsByDefault, user.ChecksForUpdates, user.HasSeenTutorial);
}

public static class GetMe
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/me", Handle)
        .Produces<Me>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> Handle(ClaimsPrincipal login, UserManager<User> users) =>
        await users.GetUserAsync(login) is { } user ? Results.Ok(Me.From(user)) : Results.Unauthorized();
}
