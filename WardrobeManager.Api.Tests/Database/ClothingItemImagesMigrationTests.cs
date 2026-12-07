using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;

namespace WardrobeManager.Api.Tests.Database;

/// <summary>
/// Verifies the copy step of the ClothingItemImages migration: the migration
/// must copy each stored image guid into the images table as the primary row
/// and leave the old column alone. The database is brought to the migration
/// before the one under test with EF's own migrator, so the old schema is
/// the real one built by the real migrations — no hand-written tables, no
/// faked history.
/// </summary>
public class ClothingItemImagesMigrationTests
{
    // The migration right before the one under test. The database is built
    // up to this point, seeded, and then the migration under test runs.
    private const string PriorMigrationId = "20261128175539_AddItemSeasonsToClothingItem";
    private const string MigrationUnderTestId = "20261128181411_AddClothingItemImages";

    private static readonly Guid FirstImageGuid = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ThirdImageGuid = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private SqliteConnection _connection;

    [SetUp]
    public void Setup()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlite(_connection).Options;
        using var context = new DatabaseContext(options);

        // Real migrations build the old schema.
        context.Database.GetService<IMigrator>().Migrate(PriorMigrationId);

        context.Users.Add(new User { Id = "migration-test-user", UserName = "migration-test" });
        context.ClothingItems.AddRange(
            new ClothingItem { Name = "Item with image", ImageGuid = FirstImageGuid, UserId = "migration-test-user" },
            new ClothingItem { Name = "Item without image", ImageGuid = null, UserId = "migration-test-user" },
            new ClothingItem { Name = "Second item with image", ImageGuid = ThirdImageGuid, UserId = "migration-test-user" });
        context.SaveChanges();
    }

    [TearDown]
    public void TearDown()
    {
        _connection.Dispose();
    }

    [Test]
    public async Task Migrate_CopiesStoredImageGuidIntoImagesTableAsPrimary()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlite(_connection).Options;
        await using var context = new DatabaseContext(options);

        // Act
        await context.Database.MigrateAsync();

        // Assert: one primary row per item that had an image; the item
        // without an image copies nothing.
        var rows = await context.ClothingItemImages
            .OrderBy(i => i.ClothingItemId)
            .Select(i => new { i.ClothingItemId, i.ImageGuid, i.IsPrimary, i.SortOrder })
            .ToListAsync();
        rows.Should().BeEquivalentTo(new[]
        {
            new { ClothingItemId = 1, ImageGuid = FirstImageGuid, IsPrimary = true, SortOrder = 0 },
            new { ClothingItemId = 3, ImageGuid = ThirdImageGuid, IsPrimary = true, SortOrder = 0 },
        });

        // Assert: the old column is untouched.
        var storedGuids = await context.ClothingItems
            .OrderBy(i => i.Id)
            .Select(i => i.ImageGuid)
            .ToListAsync();
        storedGuids.Should().Equal(FirstImageGuid, null, ThirdImageGuid);

        // Assert: the migration recorded itself as applied.
        context.Database.GetAppliedMigrations().Should().Contain(MigrationUnderTestId);
    }
}
