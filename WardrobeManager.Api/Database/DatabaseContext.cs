#region

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database.Entities;

#endregion

namespace WardrobeManager.Api.Database;

public class DatabaseContext : IdentityDbContext<User>
{
    public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
    {

    }

    public new DbSet<User> Users { get; set; }
    public DbSet<ClothingItem> ClothingItems { get; set; }
    public DbSet<ItemSeason> ItemSeasons { get; set; }
    public DbSet<ClothingItemImage> ClothingItemImages { get; set; }
    public DbSet<Log> Logs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasMany(e=> e.ServerClothingItems)
            .WithOne(e=> e.User)
            .HasForeignKey(e => e.UserId)
            .HasPrincipalKey(e => e.Id)
            .OnDelete(DeleteBehavior.Cascade) // deletes a user's clothing items when they are deleted
            .IsRequired();

        modelBuilder.Entity<ItemSeason>()
            .HasKey(s => new { s.ClothingItemId, s.Season });

        modelBuilder.Entity<ClothingItem>()
            .HasMany(e => e.ItemSeasons)
            .WithOne(s => s.ClothingItem)
            .HasForeignKey(s => s.ClothingItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClothingItemImage>()
            .HasKey(i => new { i.ClothingItemId, i.ImageGuid });

        modelBuilder.Entity<ClothingItem>()
            .HasMany(e => e.Images)
            .WithOne(i => i.ClothingItem)
            .HasForeignKey(i => i.ClothingItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
