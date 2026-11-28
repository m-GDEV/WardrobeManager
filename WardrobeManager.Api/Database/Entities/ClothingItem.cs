#region

using System.Text.Json.Serialization;
using WardrobeManager.Shared.Enums;

#endregion

namespace WardrobeManager.Api.Database.Entities;

public class ClothingItem : IDatabaseEntity
{
    public ClothingItem()
    {
    } // ONLY FOR DESERIALIZER, DO NOT USE THIS. THIS SHIT BETTER HAVE NO REFERENCES

    // deserializer needs a way to create the object without any fields so it can assign them if they exist

    // This constructor will be used to create default objects or initial objects
    // For now some of the other user editable fields will not be assigned here
    // In the future you can add this functionality to the frontend and then change this
    public ClothingItem
    (
        string name, ClothingCategory category, Season season, WearLocation wearLocation,
        bool favourited, int desiredTimesWornBeforeWash, Guid? imageGuid
    )
    {
        this.Name = name;
        this.Category = category;
        this.Season = season;
        this.WearLocation = wearLocation;
        this.Favourited = favourited;
        this.DesiredTimesWornBeforeWash = desiredTimesWornBeforeWash;
        this.ImageGuid = imageGuid;
    }

    // ---- EF Core modifies -----
    public int Id { get; set; }

    // represents a mandatory one-to-many relationship with a User as
    // the following 2 fields are not nullable
    // https://learn.microsoft.com/en-us/ef/core/modeling/relationships/one-to-many
    [JsonIgnore] // causes the serializer to run into loop
    public User User { get; set; } // navigation property

    public string UserId { get; set; }

    // ---- User modifies -----
    public string Name { get; set; }
    public ClothingCategory Category { get; set; } = ClothingCategory.None;
    public ClothingColour Colour { get; set; } = ClothingColour.None;
    public string? Notes { get; set; } = null;
    // Legacy single-season value. The ItemSeasons table is the source of
    // truth now; this column is kept only so existing rows can be copied
    // from it, and the app no longer reads or writes it.
    public Season Season { get; set; } = Season.None;
    public List<ItemSeason> ItemSeasons { get; set; } = new();
    public ClothingSize Size { get; set; } = ClothingSize.NotSpecified;

    public WearLocation WearLocation { get; set; } = WearLocation.None;

    // modified in spirit by the user, they change the image. program assigns guid
    // Kept in sync with the primary row of the Images table so list views
    // and older reads keep working; the Images table is the source of
    // truth for an item's images. Only ever written by image operations,
    // never read for the gallery itself.
    public Guid? ImageGuid { get; set; } = null;
    public List<ClothingItemImage> Images { get; set; } = new();
    public bool Favourited { get; set; } = false;

    // # of times the user wants to wear a piece of clothing before washing it
    // will be used to show something like '2 wears remaining' or 'worn 2 times extra'
    // this will be determine using this var and TimesWornSinceWash
    // realizing this later but this is not that important, kinda just for the frontend
    public int DesiredTimesWornBeforeWash { get; set; } = 0;


    // ---- Only program modifies ----
    public int TimesWornSinceWash { get; set; } = 0;

    // initialized at zero since the user can change this later
    public int TimesWornTotal { get; set; } = 0;
    public DateTime LastWorn { get; set; }

    // Soft delete. Null = active item; set to the UTC time the item was
    // deleted. The row (and its image) stay in place so the item can be
    // restored; only an explicit purge removes it.
    public DateTime? DeletedAt { get; set; } = null;

    public DateTime DateAdded { get; set; } = DateTime.UtcNow;

    // will be updated directly. at init this is fine for default
    public DateTime DateUpdated { get; set; } = DateTime.UtcNow;

    public void Wash()
    {
        TimesWornSinceWash = 0;
    }

    public void Wear()
    {
        TimesWornSinceWash += 1;
        TimesWornTotal += 1;
        LastWorn = DateTime.UtcNow;
    }
}