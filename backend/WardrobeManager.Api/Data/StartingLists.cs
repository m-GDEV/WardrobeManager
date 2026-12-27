using Microsoft.EntityFrameworkCore;

namespace WardrobeManager.Api.Data;

/// <summary>The types, colours and seasons that every account starts with.</summary>
public static class StartingLists
{
    private static readonly Dictionary<ClothingGroup, (string Default, string[] Names)> Categories = new()
    {
        [ClothingGroup.Hat] = ("Hat (unspecified)", ["Beanie", "Cap", "Sun hat"]),
        [ClothingGroup.Outerwear] = ("Outerwear (unspecified)", ["Blazer", "Coat", "Jacket", "Vest"]),
        [ClothingGroup.Top] = ("Top (unspecified)", ["Hoodie", "Long sleeve", "Polo", "Shirt", "Sweater", "T-shirt", "Tank top"]),
        [ClothingGroup.Bottom] = ("Bottom (unspecified)", ["Jeans", "Shorts", "Skirt", "Sweatpants", "Trousers"]),
        [ClothingGroup.OnePiece] = ("One-piece (unspecified)", ["Dress", "Jumpsuit", "Overalls"]),
        [ClothingGroup.SocksAndUnderwear] = ("Socks and underwear (unspecified)", ["Socks", "Tights", "Underwear"]),
        [ClothingGroup.Shoe] = ("Shoes (unspecified)", ["Boots", "Dress shoes", "Sandals", "Sneakers"]),
        [ClothingGroup.Bag] = ("Bag (unspecified)", ["Backpack", "Handbag", "Tote bag"]),
        [ClothingGroup.Accessory] = ("Accessory (unspecified)", ["Belt", "Gloves", "Jewellery", "Scarf", "Sunglasses", "Tie", "Watch"]),
        [ClothingGroup.SleepAndSwim] = ("Sleep and swim (unspecified)", ["Pyjamas", "Swimwear"]),
        [ClothingGroup.Sportswear] = ("Sportswear (unspecified)", ["Sports bottom", "Sports top"]),
    };

    private static readonly (string Name, string Hex)[] Colours =
    [
        ("Black", "#1c1b1b"), ("White", "#f7f7f4"), ("Grey", "#8b8b8b"), ("Navy", "#1f2a44"), ("Blue", "#2f5fa8"), ("Light blue", "#9dc3e6"),
        ("Green", "#3d7a46"), ("Olive", "#6b6b3a"), ("Yellow", "#e8c547"), ("Orange", "#dd7a2f"), ("Red", "#b3262e"), ("Burgundy", "#6b1f2e"),
        ("Pink", "#e6a1b3"), ("Purple", "#6f4a8e"), ("Brown", "#6b4630"), ("Beige", "#d8c3a0"),
    ];

    private static readonly string[] Seasons = ["Spring", "Summer", "Autumn", "Winter"];

    public static void Add(AppDb db, Guid userId, DateTimeOffset now)
    {
        foreach (var (group, (defaultName, names)) in Categories)
        {
            db.Categories.Add(new Category { Id = Guid.NewGuid(), UserId = userId, ClothingGroup = group, Name = defaultName, IsDefaultForGroup = true });
            db.Categories.AddRange(names.Select(name => new Category { Id = Guid.NewGuid(), UserId = userId, ClothingGroup = group, Name = name }));
        }

        db.Colours.AddRange(Colours.Select(c => new Colour { Id = Guid.NewGuid(), UserId = userId, Name = c.Name, Hex = c.Hex }));
        // Slightly in the past, so a season the user adds always comes after these.
        db.Seasons.AddRange(Seasons.Select((name, i) => new Season { Id = Guid.CreateVersion7(now.AddMilliseconds(i - Seasons.Length)), UserId = userId, Name = name }));
    }

    /// <summary>For accounts from before these lists existed. The default types can't be deleted, so an account without any never had them.</summary>
    public static async Task AddMissingAsync(AppDb db, DateTimeOffset now)
    {
        foreach (var userId in await db.Users.Where(u => !db.Categories.Any(c => c.UserId == u.Id)).Select(u => u.Id).ToArrayAsync()) Add(db, userId, now);
        await db.SaveChangesAsync();
    }
}
