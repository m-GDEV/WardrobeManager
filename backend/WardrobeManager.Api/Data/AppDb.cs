using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WardrobeManager.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemPhoto> ItemPhotos => Set<ItemPhoto>();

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
            user.ToTable("User", t => t.HasCheckConstraint("CK_User_Name", $"length(trim(Name)) BETWEEN 1 AND {User.NameMaxLength}"));
        });

        model.Entity<Item>(item =>
        {
            item.ToTable("Item");
            item.Property(i => i.Id).ValueGeneratedNever();
            item.HasOne<User>().WithMany().HasForeignKey(i => i.UserId);
            item.HasIndex(i => new { i.UserId, i.CreatedAt });
        });

        model.Entity<ItemPhoto>(photo =>
        {
            photo.ToTable("ItemPhoto", t =>
            {
                t.HasCheckConstraint("CK_ItemPhoto_Size", "Width > 0 AND Height > 0");
                t.HasCheckConstraint("CK_ItemPhoto_SortOrder", "SortOrder >= 0");
                t.HasCheckConstraint("CK_ItemPhoto_FileHash", "length(FileHash) = 64");
                t.HasCheckConstraint("CK_ItemPhoto_Format", "Format IN ('Jpeg', 'Png', 'Heic')");
            });
            photo.Property(p => p.Id).ValueGeneratedNever();
            photo.Property(p => p.Format).HasConversion<string>();
            // Both columns together, so a photo can never belong to someone else's item.
            photo.HasOne<Item>().WithMany(i => i.Photos)
                .HasForeignKey(p => new { p.ItemId, p.UserId }).HasPrincipalKey(i => new { i.Id, i.UserId });
            photo.HasIndex(p => new { p.ItemId, p.SortOrder });
            photo.HasIndex(p => new { p.UserId, p.UploadId }).IsUnique();
        });

        // Identity's login code expects these three, even though they stay empty for now.
        model.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaim");
        model.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogin");
        model.Entity<IdentityUserToken<Guid>>().ToTable("UserToken");
    }
}
