using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Database;

/// <summary>
/// Verifies the copy step of the ItemSeasons migration against a database
/// that still has the old single-season schema: the migration must copy
/// each stored season into the join table and leave the old column alone.
/// </summary>
public class ItemSeasonsMigrationTests
{
    private static readonly string[] PriorMigrationIds =
    {
        "20260217044501_Init",
        "20260217045615_FixForeignKey",
        "20260219031826_NotSure",
        "20260223053247_RemoveStupidPrimaryKeyThingAndSwitchToUsingUserManager",
        "20260227172446_AddSizeToClothingItem",
        "20261128031913_AddColourAndNotesToClothingItem",
        "20261128164120_AddDeletedAtToClothingItem",
    };

    private SqliteConnection _connection;

    [SetUp]
    public void Setup()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var command = _connection.CreateCommand();
        var historyRows = string.Join(", ",
            PriorMigrationIds.Select(id => $"('{id}', '10.0.3')"));
        command.CommandText = $@"
            CREATE TABLE ""__EFMigrationsHistory"" (
                ""MigrationId"" TEXT NOT NULL CONSTRAINT ""PK___EFMigrationsHistory"" PRIMARY KEY,
                ""ProductVersion"" TEXT NOT NULL
            );
            INSERT INTO ""__EFMigrationsHistory"" (""MigrationId"", ""ProductVersion"")
            VALUES {historyRows};
            CREATE TABLE ""ClothingItems"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_ClothingItems"" PRIMARY KEY AUTOINCREMENT,
                ""Season"" INTEGER NOT NULL
            );
            INSERT INTO ""ClothingItems"" (""Id"", ""Season"") VALUES
                (1, 2),
                (2, 5),
                (3, 0),
                (4, 8),
                (5, 4);
        ";
        command.ExecuteNonQuery();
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
        // expand to their parts; None (item 3) copies nothing.
        var rows = await context.ItemSeasons
            .OrderBy(s => s.ClothingItemId).ThenBy(s => s.Season)
            .Select(s => new { s.ClothingItemId, s.Season })
            .ToListAsync();
        rows.Should().BeEquivalentTo(new[]
        {
            new { ClothingItemId = 1, Season = Season.Winter },
            new { ClothingItemId = 2, Season = Season.Fall },
            new { ClothingItemId = 2, Season = Season.Winter },
            new { ClothingItemId = 4, Season = Season.Summer },
            new { ClothingItemId = 4, Season = Season.Fall },
            new { ClothingItemId = 5, Season = Season.Summer },
        });

        // Assert: the old column is untouched.
        using var command = _connection.CreateCommand();
        command.CommandText = @"SELECT ""Season"" FROM ""ClothingItems"" ORDER BY ""Id""";
        var storedSeasons = new List<int>();
        using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                storedSeasons.Add(reader.GetInt32(0));
            }
        }
        storedSeasons.Should().Equal(2, 5, 0, 8, 4);

        // Assert: the migration recorded itself as applied.
        command.CommandText =
            @"SELECT COUNT(*) FROM ""__EFMigrationsHistory"" WHERE ""MigrationId"" = '20261128175539_AddItemSeasonsToClothingItem'";
        var applied = (long)await command.ExecuteScalarAsync();
        applied.Should().Be(1);
    }
}
