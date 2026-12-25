namespace WardrobeManager.Api.Data;

public class Season
{
    public const int NameMaxLength = 50;

    /// <summary>Starts with the time it was made, so sorting by it keeps the seasons in the order they were added.</summary>
    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string Name { get; set; }
}

public class ItemSeason
{
    public Guid ItemId { get; init; }
    public required Guid SeasonId { get; init; }
    public required Guid UserId { get; init; }
}
