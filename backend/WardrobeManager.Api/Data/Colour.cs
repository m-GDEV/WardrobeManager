namespace WardrobeManager.Api.Data;

public class Colour
{
    public const int NameMaxLength = 50;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string Name { get; set; }

    /// <summary>Such as #1f2a44, in small letters.</summary>
    public required string Hex { get; set; }
}

public class ItemColour
{
    public Guid ItemId { get; init; }
    public required Guid ColourId { get; init; }
    public required Guid UserId { get; init; }
}
