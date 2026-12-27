namespace WardrobeManager.Api.Features.Lists;

/// <summary>The id of what was just added.</summary>
public record Created(Guid Id);

internal static class Answers
{
    public static IResult NameTaken(string what) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = [$"You already have a {what} with this name."] });

    public static IResult WrongReplacement() =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["ReplacementId"] = ["Choose another replacement. This one doesn't exist."] });
}
