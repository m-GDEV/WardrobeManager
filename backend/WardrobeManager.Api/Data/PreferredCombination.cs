namespace WardrobeManager.Api.Data;

/// <summary>Clothes that go well together. Shuffling an outfit picks them together more often. It has at least two items.</summary>
public class PreferredCombination
{
    public const int MinItems = 2;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }

    public List<PreferredCombinationItem> Items { get; } = [];
}

public class PreferredCombinationItem
{
    public Guid PreferredCombinationId { get; init; }
    public required Guid ItemId { get; init; }
    public required Guid UserId { get; init; }
}
