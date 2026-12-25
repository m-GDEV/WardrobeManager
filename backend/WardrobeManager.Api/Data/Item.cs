namespace WardrobeManager.Api.Data;

/// <summary>One piece of clothing.</summary>
public class Item
{
    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }

    public List<ItemPhoto> Photos { get; } = [];
}
