namespace WardrobeManager.Api.Data;

/// <summary>
/// What the user plans to wear on a day. Once the day is over, it counts as worn unless it's skipped, so this is also the history.
/// It has its own copy of the items, so changing an outfit later never changes the past.
/// </summary>
public class PlannedOutfit
{
    public const int MaxPerDay = 10;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }

    /// <summary>The day on the user's phone, without a time zone.</summary>
    public required DateOnly Date { get; init; }

    /// <summary>Empty when it was put together only for this day, or when the outfit was deleted.</summary>
    public Guid? CopiedFromOutfitId { get; init; }
    public Outfit? CopiedFromOutfit { get; init; }

    /// <summary>The user didn't wear it after all.</summary>
    public bool IsSkipped { get; set; }

    public List<PlannedOutfitItem> Items { get; } = [];
}

public class PlannedOutfitItem
{
    public Guid PlannedOutfitId { get; init; }
    public required Guid ItemId { get; init; }
    public required Guid UserId { get; init; }
}
