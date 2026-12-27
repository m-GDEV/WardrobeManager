using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WardrobeManager.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemPhoto> ItemPhotos => Set<ItemPhoto>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Colour> Colours => Set<Colour>();
    public DbSet<ItemColour> ItemColours => Set<ItemColour>();
    public DbSet<Season> Seasons => Set<Season>();
    public DbSet<Size> Sizes => Set<Size>();
    public DbSet<ItemSeason> ItemSeasons => Set<ItemSeason>();
    public DbSet<Outfit> Outfits => Set<Outfit>();
    public DbSet<OutfitItem> OutfitItems => Set<OutfitItem>();
    public DbSet<PlannedOutfit> PlannedOutfits => Set<PlannedOutfit>();
    public DbSet<PlannedOutfitItem> PlannedOutfitItems => Set<PlannedOutfitItem>();
    public DbSet<PreferredCombination> PreferredCombinations => Set<PreferredCombination>();
    public DbSet<PreferredCombinationItem> PreferredCombinationItems => Set<PreferredCombinationItem>();
    public DbSet<LogEntry> LogEntries => Set<LogEntry>();

    // SQLite forgets that a time is UTC, and then the app would read it as local time.
    protected override void ConfigureConventions(ModelConfigurationBuilder conventions) =>
        conventions.Properties<DateTime>().HaveConversion<UtcConverter>();

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        // SQLite ignores maximum lengths, so the database needs its own check.
        model.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(User.NameMaxLength);
            user.Property(u => u.ChecksForUpdates).HasDefaultValue(true);
            user.ToTable("User", t => t.HasCheckConstraint("CK_User_Name", $"length(trim(Name)) BETWEEN 1 AND {User.NameMaxLength}"));
        });

        model.Entity<Item>(item =>
        {
            item.ToTable("Item", t =>
            {
                t.HasCheckConstraint("CK_Item_Name", $"length(trim(Name)) BETWEEN 1 AND {Item.NameMaxLength}");
                t.HasCheckConstraint("CK_Item_Size", $"length(trim(Size)) BETWEEN 1 AND {Item.SizeMaxLength}");
                t.HasCheckConstraint("CK_Item_OwnershipStatus", "OwnershipStatus IN ('Owned', 'Considering')");
                t.HasCheckConstraint("CK_Item_Notes", $"length(trim(Notes)) BETWEEN 1 AND {Item.NotesMaxLength}");
            });
            item.Property(i => i.Id).ValueGeneratedNever();
            item.Property(i => i.Ownership).HasColumnName("OwnershipStatus").HasConversion<string>().HasDefaultValue(OwnershipStatus.Owned);
            item.HasOne<User>().WithMany().HasForeignKey(i => i.UserId);
            item.HasIndex(i => new { i.UserId, i.CreatedAt });
            // Every link below includes the owner, so an item can never use someone else's lists.
            item.HasOne<Category>().WithMany().HasForeignKey(i => new { i.CategoryId, i.UserId }).HasPrincipalKey(c => new { c.Id, c.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ItemPhoto>(photo =>
        {
            photo.ToTable("ItemPhoto", t =>
            {
                t.HasCheckConstraint("CK_ItemPhoto_Size", "Width > 0 AND Height > 0");
                t.HasCheckConstraint("CK_ItemPhoto_SortOrder", "SortOrder >= 0");
                t.HasCheckConstraint("CK_ItemPhoto_FileHash", "length(FileHash) = 64");
                t.HasCheckConstraint("CK_ItemPhoto_BackgroundRemovalStatus", "BackgroundRemovalStatus IN ('NotRequested', 'Pending', 'Done', 'Failed')");
                t.HasCheckConstraint("CK_ItemPhoto_Format", "Format IN ('Jpeg', 'Png', 'Heic')");
            });
            photo.Property(p => p.Id).ValueGeneratedNever();
            photo.Property(p => p.Format).HasConversion<string>();
            photo.Property(p => p.Background).HasColumnName("BackgroundRemovalStatus").HasConversion<string>().HasDefaultValue(BackgroundRemovalStatus.NotRequested);
            // Both columns together, so a photo can never belong to someone else's item.
            photo.HasOne<Item>().WithMany(i => i.Photos)
                .HasForeignKey(p => new { p.ItemId, p.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
            photo.HasIndex(p => new { p.ItemId, p.SortOrder });
            photo.HasIndex(p => new { p.UserId, p.UploadId }).IsUnique();
            // Not unique, because the user may add the same photo again on purpose.
            photo.HasIndex(p => new { p.UserId, p.FileHash });
        });

        model.Entity<Category>(category =>
        {
            category.ToTable("Category", t =>
            {
                t.HasCheckConstraint("CK_Category_Name", $"length(trim(Name)) BETWEEN 1 AND {Category.NameMaxLength}");
                t.HasCheckConstraint("CK_Category_ClothingGroup", $"ClothingGroup IN ({string.Join(", ", Enum.GetNames<ClothingGroup>().Select(g => $"'{g}'"))})");
            });
            category.Property(c => c.Id).ValueGeneratedNever();
            category.Property(c => c.ClothingGroup).HasConversion<string>();
            category.Property(c => c.Name).UseCollation("NOCASE");
            category.HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
            category.HasIndex(c => new { c.UserId, c.ClothingGroup, c.Name }).IsUnique();
            category.HasIndex(c => new { c.UserId, c.ClothingGroup }).IsUnique().HasFilter("IsDefaultForGroup");
        });

        model.Entity<Colour>(colour =>
        {
            colour.ToTable("Colour", t =>
            {
                t.HasCheckConstraint("CK_Colour_Name", $"length(trim(Name)) BETWEEN 1 AND {Colour.NameMaxLength}");
                t.HasCheckConstraint("CK_Colour_Hex", "length(Hex) = 7 AND Hex GLOB '#[0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f]'");
            });
            colour.Property(c => c.Id).ValueGeneratedNever();
            colour.Property(c => c.Name).UseCollation("NOCASE");
            colour.HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
            colour.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
        });

        model.Entity<ItemColour>(link =>
        {
            link.ToTable("ItemColour");
            link.HasKey(l => new { l.ItemId, l.ColourId });
            link.HasOne<Item>().WithMany(i => i.Colours).HasForeignKey(l => new { l.ItemId, l.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
            link.HasOne<Colour>().WithMany().HasForeignKey(l => new { l.ColourId, l.UserId }).HasPrincipalKey(c => new { c.Id, c.UserId });
        });

        model.Entity<Season>(season =>
        {
            season.ToTable("Season", t => t.HasCheckConstraint("CK_Season_Name", $"length(trim(Name)) BETWEEN 1 AND {Season.NameMaxLength}"));
            season.Property(s => s.Id).ValueGeneratedNever();
            season.Property(s => s.Name).UseCollation("NOCASE");
            season.HasOne<User>().WithMany().HasForeignKey(s => s.UserId);
            season.HasIndex(s => new { s.UserId, s.Name }).IsUnique();
        });

        model.Entity<Size>(size =>
        {
            size.ToTable("Size", t => t.HasCheckConstraint("CK_Size_Name", $"length(trim(Name)) BETWEEN 1 AND {Item.SizeMaxLength}"));
            size.Property(s => s.Id).ValueGeneratedNever();
            size.Property(s => s.Name).UseCollation("NOCASE");
            size.HasOne<User>().WithMany().HasForeignKey(s => s.UserId);
            size.HasIndex(s => new { s.UserId, s.Name }).IsUnique();
        });

        model.Entity<ItemSeason>(link =>
        {
            link.ToTable("ItemSeason");
            link.HasKey(l => new { l.ItemId, l.SeasonId });
            link.HasOne<Item>().WithMany(i => i.Seasons).HasForeignKey(l => new { l.ItemId, l.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
            link.HasOne<Season>().WithMany().HasForeignKey(l => new { l.SeasonId, l.UserId }).HasPrincipalKey(s => new { s.Id, s.UserId });
        });

        model.Entity<Outfit>(outfit =>
        {
            outfit.ToTable("Outfit", t => t.HasCheckConstraint("CK_Outfit_Name", $"length(trim(Name)) BETWEEN 1 AND {Outfit.NameMaxLength}"));
            outfit.Property(o => o.Id).ValueGeneratedNever();
            outfit.HasOne<User>().WithMany().HasForeignKey(o => o.UserId);
            outfit.HasIndex(o => new { o.UserId, o.CreatedAt });
        });

        model.Entity<OutfitItem>(link =>
        {
            link.ToTable("OutfitItem");
            link.HasKey(l => new { l.OutfitId, l.ItemId });
            link.HasOne<Outfit>().WithMany(o => o.Items).HasForeignKey(l => new { l.OutfitId, l.UserId }).HasPrincipalKey(o => new { o.Id, o.UserId });
            link.HasOne<Item>().WithMany().HasForeignKey(l => new { l.ItemId, l.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
        });

        model.Entity<PlannedOutfit>(plan =>
        {
            plan.ToTable("PlannedOutfit");
            plan.Property(p => p.Id).ValueGeneratedNever();
            plan.HasOne<User>().WithMany().HasForeignKey(p => p.UserId);
            // The plan stays when the outfit gets deleted.
            plan.HasOne(p => p.CopiedFromOutfit).WithMany().HasForeignKey(p => p.CopiedFromOutfitId).OnDelete(DeleteBehavior.SetNull);
            plan.HasIndex(p => new { p.UserId, p.Date });
        });

        model.Entity<PlannedOutfitItem>(link =>
        {
            link.ToTable("PlannedOutfitItem");
            link.HasKey(l => new { l.PlannedOutfitId, l.ItemId });
            link.HasOne<PlannedOutfit>().WithMany(p => p.Items).HasForeignKey(l => new { l.PlannedOutfitId, l.UserId }).HasPrincipalKey(p => new { p.Id, p.UserId });
            link.HasOne<Item>().WithMany().HasForeignKey(l => new { l.ItemId, l.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
        });

        model.Entity<PreferredCombination>(combination =>
        {
            combination.ToTable("PreferredCombination");
            combination.Property(c => c.Id).ValueGeneratedNever();
            combination.HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
        });

        model.Entity<PreferredCombinationItem>(link =>
        {
            link.ToTable("PreferredCombinationItem");
            link.HasKey(l => new { l.PreferredCombinationId, l.ItemId });
            link.HasOne<PreferredCombination>().WithMany(c => c.Items).HasForeignKey(l => new { l.PreferredCombinationId, l.UserId }).HasPrincipalKey(c => new { c.Id, c.UserId });
            link.HasOne<Item>().WithMany().HasForeignKey(l => new { l.ItemId, l.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
        });

        model.Entity<LogEntry>(entry =>
        {
            entry.ToTable("LogEntry", t =>
            {
                t.HasCheckConstraint("CK_LogEntry_Severity", "Severity IN ('Info', 'Warning', 'Error')");
                t.HasCheckConstraint("CK_LogEntry_Origin", "Origin IN ('Frontend', 'Backend')");
                t.HasCheckConstraint("CK_LogEntry_Message", $"length(Message) BETWEEN 1 AND {LogEntry.MessageMaxLength}");
                t.HasCheckConstraint("CK_LogEntry_Details", $"length(Details) BETWEEN 1 AND {LogEntry.DetailsMaxLength}");
            });
            entry.Property(e => e.Id).ValueGeneratedNever();
            entry.Property(e => e.Severity).HasConversion<string>();
            entry.Property(e => e.Origin).HasConversion<string>();
            entry.HasOne<User>().WithMany().HasForeignKey(e => e.UserId);
            entry.HasIndex(e => e.CreatedAt);
        });

        // Identity's login code expects these three, even though they stay empty for now.
        model.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
        model.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        model.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
    }
}
