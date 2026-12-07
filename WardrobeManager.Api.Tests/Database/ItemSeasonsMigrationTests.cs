using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Database;

/// <summary>
/// Verifies the copy step of the ItemSeasons migration: the migration must copy
/// each stored season into the join table and leave the old column alone.
/// The database is brought to the migration before the one under test with
/// EF's own migrator, so the old schema is the real one built by the real
/// migrations — no hand-written tables, no faked history.
/// </summary>
public class ItemSeasonsMigrationTests
{
    // The migration right before the one under test. The database is built
    // up to this point, seeded, and then the migration under test runs.
    private const string PriorMigrationId = "20261128164120_AddDeletedAtToClothingItem";
    private const string MigrationUnderTestId = "20261128175539_AddItemSeasonsToClothingItem";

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
            new ClothingItem { Name = "Winter item", Season = Season.Winter, UserId = "migration-test-user" },
            new ClothingItem { Name = "Fall and winter item", Season = Season.FallAndWinter, UserId = "migration-test-user" },
            new ClothingItem { Name = "Untagged item", Season = Season.None, UserId = "migration-test-user" },
            new ClothingItem { Name = "Summer and fall item", Season = Season.SummerAndFall, UserId = "migration-test-user" },
            new ClothingItem { Name = "Summer item", Season = Season.Summer, UserId = "migration-test-user" });
        context.SaveChanges();
    }

    [TearDown]
    public void TearDown()
    {
        _connection.Dispose();
    }

    [Test]
    public async Task Migrate_CopiesStoredSeasonsIntoJoinTable()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlite(_connection).Options;
        await using var context = new DatabaseContext(options);

        // Act
        await context.Database.MigrateAsync();

        // Assert: the join table holds the copied seasons. Combined values
        // expand to their parts; None copies nothing. The old column is
        // untouched.
        var items = await context.ClothingItems
            .OrderBy(i => i.Id)
            .Select(i => new
            {
                i.Name,
                Seasons = i.ItemSeasons.Select(s => s.Season).OrderBy(s => s).ToList(),
                OldSeason = i.Season,
            })
            .ToListAsync();
        items.Should().BeEquivalentTo(new[]
        {
            new { Name = "Winter item", Seasons = new List<Season> { Season.Winter }, OldSeason = Season.Winter },
            new { Name = "Fall and winter item", Seasons = new List<Season> { Season.Fall, Season.Winter }, OldSeason = Season.FallAndWinter },
            new { Name = "Untagged item", Seasons = new List<Season>(), OldSeason = Season.None },
            new { Name = "Summer and fall item", Seasons = new List<Season> { Season.Fall, Season.Summer }, OldSeason = Season.SummerAndFall },
            new { Name = "Summer item", Seasons = new List<Season> { Season.Summer }, OldSeason = Season.Summer },
        });

        // Assert: the migration recorded itself as applied.
        context.Database.GetAppliedMigrations().Should().Contain(MigrationUnderTestId);
    }
}
