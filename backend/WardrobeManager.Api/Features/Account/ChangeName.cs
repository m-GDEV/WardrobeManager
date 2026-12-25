using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Account;

public record ChangeNameRequest([Required, MaxLength(User.NameMaxLength)] string Name);

public static class ChangeName
{
    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/me/name", Handle)
        .Produces<Me>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<IResult> Handle(ChangeNameRequest request, ClaimsPrincipal login, UserManager<User> users)
    {
        if (await users.GetUserAsync(login) is not { } user) return Results.Unauthorized();

        user.Name = request.Name.Trim();
        var result = await users.UpdateAsync(user);
        return result.Succeeded
            ? Results.Ok(new Me(user.Name, user.Email!))
            : Results.Problem("Your name was changed somewhere else at the same moment. Try again.", statusCode: StatusCodes.Status409Conflict);
    }
}
