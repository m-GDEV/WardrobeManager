namespace WardrobeManager.Api.Data;

/// <summary>A size the user can choose. Items keep the size as text, and that text is always the name of one of these.</summary>
public class Size
{
    /// <summary>Starts with the time it was made, so sorting by it keeps the sizes in the order they were added.</summary>
    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string Name { get; set; }
}
