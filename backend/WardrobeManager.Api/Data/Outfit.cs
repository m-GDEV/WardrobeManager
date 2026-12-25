namespace WardrobeManager.Api.Data;

/// <summary>Clothes the user wants to wear together. It has at least one item.</summary>
public class Outfit
{
    public const int NameMaxLength = 100;
    public const int MaxItems = 30;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? Name { get; set; }

    public List<OutfitItem> Items { get; } = [];
}

public class OutfitItem
{
    public Guid OutfitId { get; init; }
    public required Guid ItemId { get; init; }
    public required Guid UserId { get; init; }
}
