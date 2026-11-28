using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database;

namespace WardrobeManager.Api.Tests.Database;

/// <summary>
/// Verifies the copy step of the ClothingItemImages migration against a
/// database that still has the old single-image schema: the migration must
/// copy each stored image guid into the join table as the primary row and
/// leave the old column alone.
/// </summary>
public class ClothingItemImagesMigrationTests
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
        "20261128175539_AddItemSeasonsToClothingItem",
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
                ""ImageGuid"" TEXT
            );
            INSERT INTO ""ClothingItems"" (""Id"", ""ImageGuid"") VALUES
                (1, '11111111-1111-1111-1111-111111111111'),
                (2, NULL),
                (3, '33333333-3333-3333-3333-333333333333');
        ";
        command.ExecuteNonQuery();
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
            new
            {
                ClothingItemId = 1,
                ImageGuid = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                IsPrimary = true,
                SortOrder = 0,
            },
            new
            {
                ClothingItemId = 3,
                ImageGuid = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                IsPrimary = true,
                SortOrder = 0,
            },
        });

        // Assert: the old column is untouched.
        using var command = _connection.CreateCommand();
        command.CommandText = @"SELECT ""ImageGuid"" FROM ""ClothingItems"" ORDER BY ""Id""";
        var storedGuids = new List<string?>();
        using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                storedGuids.Add(reader.IsDBNull(0) ? null : reader.GetString(0));
            }
        }
        storedGuids.Should().BeEquivalentTo(new string?[]
        {
            "11111111-1111-1111-1111-111111111111",
            null,
            "33333333-3333-3333-3333-333333333333",
        });
    }
}
