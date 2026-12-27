namespace WardrobeManager.Api.Data;

/// <summary>
/// What a piece of clothing does in an outfit. The user can't change these, because outfits are built from them.
/// A new kind of clothing only belongs here if it behaves differently in an outfit. Otherwise it's a <see cref="Category"/>.
/// </summary>
public enum ClothingGroup { Hat, Outerwear, Top, Bottom, OnePiece, SocksAndUnderwear, Shoe, Bag, Accessory, SleepAndSwim, Sportswear }

/// <summary>A type of clothing, such as T-shirt. On screen it's called a type.</summary>
public class Category
{
    public const int NameMaxLength = 50;

    public Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required ClothingGroup ClothingGroup { get; init; }
    public required string Name { get; set; }

    /// <summary>Every group has one, for items that are sorted no further. It can be renamed but not deleted.</summary>
    public bool IsDefaultForGroup { get; init; }
}
