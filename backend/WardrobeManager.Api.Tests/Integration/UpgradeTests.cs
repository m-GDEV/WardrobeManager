using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Photos;
using WardrobeManager.Api.Infrastructure;

namespace WardrobeManager.Api.Tests.Integration;

public class UpgradeTests
{
    private const string OldVersion = "20261224075258_CreateAccount";

    private string _folder = null!;
    private string Database => Path.Combine(_folder, "wardrobe.db");
    private string Backups => Path.Combine(_folder, "backups");
    private string[] Copies => Directory.Exists(Backups) ? [.. Directory.GetFiles(Backups, "*.db").Order()] : [];

    [SetUp]
    public void CreateFolder() => _folder = Directory.CreateTempSubdirectory("wardrobe-test-").FullName;

    [TearDown]
    public void DeleteFolder()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    [Test]
    public async Task AnUpgradeKeepsAllDataAndACopyOfTheOldDatabase()
    {
        await CreateOldDatabaseAsync();
        var before = await ReadAsync(Database, "SELECT Id, Name, Email, PasswordHash, CreatedAt FROM User");

        await StartAsync(async client =>
        {
            await LogInAsync(client);
            await TestServer.UploadAsync(client);
        });

        // Logging in doesn't change the account.
        Assert.That(await ReadAsync(Database, "SELECT Id, Name, Email, PasswordHash, CreatedAt FROM User"), Is.EqualTo(before));
        Assert.That(Copies, Has.Length.EqualTo(1));
        Assert.That(Copies[0], Does.EndWith($"-{OldVersion}.db"));
        Assert.That(await ReadAsync(Copies[0], "SELECT Id, Name, Email, PasswordHash, CreatedAt FROM User"), Is.EqualTo(before));
        Assert.That(await ReadAsync(Copies[0], "SELECT MigrationId FROM __EFMigrationsHistory"), Is.EqualTo(OldVersion));
        Assert.That(Directory.GetFiles(Backups), Has.Length.EqualTo(1), "Nothing unfinished stays behind.");
    }

    [Test]
    public async Task ItemsFromBeforeTypesExistedKeepTheirPhotoAndGetLists()
    {
        UploadedPhoto photo = null!;
        await StartAsync(async client =>
        {
            await client.PostAsJsonAsync("/api/setup", TestServer.Account());
            await LogInAsync(client);
            photo = await TestServer.UploadAsync(client);
        });
        await using (var db = Open()) await db.GetService<IMigrator>().MigrateAsync("20261225092227_AddItemsAndPhotos");

        for (var start = 0; start < 2; start++)
        {
            await StartAsync(async client =>
            {
                await LogInAsync(client);
                var item = (await client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Single();
                Assert.That((item.Id, item.PhotoId, item.CategoryId, item.Name), Is.EqualTo((photo.ItemId, photo.PhotoId, (Guid?)null, (string?)null)));
                Assert.That((await client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/original")), Is.Not.Empty);
                Assert.That((await client.GetFromJsonAsync<JsonObject>("/api/lists"))!["seasons"]!.AsArray(), Has.Count.EqualTo(4));
            });
        }
    }

    [Test]
    public async Task SizesThatWereTypedInJoinTheList()
    {
        await StartAsync(async client =>
        {
            await client.PostAsJsonAsync("/api/setup", TestServer.Account());
            await LogInAsync(client);
            for (var i = 0; i < 4; i++) await TestServer.UploadAsync(client);
        });
        await using (var db = Open()) await db.GetService<IMigrator>().MigrateAsync("20261225113051_AddUpdateCheck");
        await RunAsync("""
            UPDATE Item SET Size = (SELECT Text FROM (SELECT 1 AS Place, 'm' AS Text UNION SELECT 2, 'EU 42' UNION SELECT 3, 'eu 42') WHERE Place = (SELECT count(*) FROM Item AS other WHERE other.Id <= Item.Id));
            UPDATE Category SET Name = Name || ' (unspecified)' WHERE IsDefaultForGroup AND ClothingGroup IN ('Hat', 'Top');
            UPDATE Category SET Name = 'Any shoe' WHERE IsDefaultForGroup AND ClothingGroup = 'Shoe';
            INSERT INTO Category SELECT '00000000-0000-0000-0000-000000000001', UserId, ClothingGroup, 'Top', 0 FROM Category WHERE IsDefaultForGroup AND ClothingGroup = 'Top';
            """);

        await StartAsync(async client =>
        {
            await LogInAsync(client);
            var lists = (await client.GetFromJsonAsync<JsonObject>("/api/lists"))!;
            Assert.That(lists["sizes"]!.AsArray().Select(s => $"{s!["name"]} {s["itemCount"]}"), Is.EqualTo(new[] { "XS 0", "S 0", "M 1", "L 0", "XL 0", "XXL 0", "One size 0", "EU 42 2" }));
            var defaults = lists["categories"]!.AsArray().Where(c => c!["isDefaultForGroup"]!.GetValue<bool>()).Select(c => c!["name"]!.GetValue<string>()).ToArray();
            Assert.That(defaults, Does.Contain("Hat").And.Contain("Any shoe").And.Contain("Top (unspecified)"), "Two types in a group can't have the same name.");
            Assert.That((await client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Select(i => i.Size).Order(), Is.EqualTo(new[] { null, "EU 42", "EU 42", "M" }));
        });
    }

    [Test]
    public async Task ARestoredCopyHasItsItemsAndPhotos()
    {
        UploadedPhoto photo = null!;
        await StartAsync(async client =>
        {
            await client.PostAsJsonAsync("/api/setup", TestServer.Account());
            await LogInAsync(client);
            photo = await TestServer.UploadAsync(client);
        });
        string copy;
        await using (var db = Open()) copy = new DatabaseBackup(db, TimeProvider.System).Make("test");
        await RunAsync("DELETE FROM ItemPhoto; DELETE FROM Item; DELETE FROM User");

        Restore(copy);

        await StartAsync(async client =>
        {
            await LogInAsync(client);
            Assert.That((await client.GetFromJsonAsync<ItemSummary[]>("/api/items", TestServer.Json))!.Single().Id, Is.EqualTo(photo.ItemId));
            foreach (var size in new[] { "small", "large", "original" })
                Assert.That(await client.GetByteArrayAsync($"/api/photos/{photo.PhotoId}/{size}"), Is.Not.Empty);
        });
    }

    [Test]
    public async Task AFailedUpgradeSaysHowToRestoreAndKeepsOneCopy()
    {
        await CreateOldDatabaseAsync();
        // The upgrade wants to create this table itself.
        await RunAsync("CREATE TABLE ItemPhoto (Id TEXT)");

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var problem = (await Assert.ThrowsAsync<DatabaseProblemException>(() => StartAsync()))!;
            Assert.That(problem.Message, Does.Contain("upgrade failed").And.Contain(Copies.Single()));
        }

        Restore(Copies.Single());
        await RunAsync("DROP TABLE ItemPhoto");
        await StartAsync(LogInAsync);
        Assert.That(Copies, Has.Length.EqualTo(1));
        Assert.That(Directory.GetFiles(Backups), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task WithoutAGoodCopyNothingIsUpgraded()
    {
        await CreateOldDatabaseAsync();
        await File.WriteAllTextAsync(Backups, "A file where the folder should be");

        var problem = (await Assert.ThrowsAsync<DatabaseProblemException>(() => StartAsync()))!;

        Assert.That(problem.Message, Does.Contain("wasn't upgraded"));
        Assert.That(await ReadAsync(Database, "SELECT MigrationId FROM __EFMigrationsHistory"), Is.EqualTo(OldVersion));
    }

    [Test]
    public async Task ADamagedDatabaseIsNotUpgraded()
    {
        await CreateOldDatabaseAsync();
        // Only the index is wrong, so the database still opens and only a full check notices.
        await RunAsync("""
            CREATE TABLE Broken (Id INTEGER); CREATE INDEX BrokenIndex ON Broken (Id); INSERT INTO Broken VALUES (1);
            PRAGMA writable_schema = ON;
            UPDATE sqlite_master SET rootpage = (SELECT rootpage FROM sqlite_master WHERE name = 'Broken') WHERE name = 'BrokenIndex';
            """);

        var problem = (await Assert.ThrowsAsync<DatabaseProblemException>(() => StartAsync()))!;

        Assert.That(problem.Message, Does.Contain("wasn't upgraded"));
        Assert.That(Copies, Is.Empty);
    }

    [Test]
    public async Task AFileThatIsNoDatabaseStopsTheServer()
    {
        await File.WriteAllTextAsync(Database, new string('x', 5000));

        var problem = (await Assert.ThrowsAsync<DatabaseProblemException>(() => StartAsync()))!;

        Assert.That(problem.Message, Does.Contain("can't be read"));
        Assert.That(await File.ReadAllTextAsync(Database), Is.EqualTo(new string('x', 5000)));
    }

    [Test]
    public async Task ANewerDatabaseIsRefused()
    {
        await StartAsync();
        await RunAsync("INSERT INTO __EFMigrationsHistory VALUES ('99990101000000_FromTheFuture', '99.0.0')");

        var problem = (await Assert.ThrowsAsync<DatabaseProblemException>(() => StartAsync()))!;

        Assert.That(problem.Message, Does.Contain("newer server").And.Contain("FromTheFuture"));
        Assert.That(Copies, Is.Empty);
    }

    [Test]
    public async Task OnlyTheOldestCopiesGo()
    {
        await CreateOldDatabaseAsync();
        Directory.CreateDirectory(Backups);
        for (var day = 1; day <= 6; day++) await File.WriteAllTextAsync(Path.Combine(Backups, $"2026-01-0{day}-120000-old.db"), $"{day}");

        await StartAsync();

        Assert.That(Copies, Has.Length.EqualTo(DatabaseBackup.CopiesToKeep));
        Assert.That(Copies[..^1].Select(File.ReadAllText), Is.EqualTo(new[] { "3", "4", "5", "6" }), "Earlier copies stay as they were.");
        Assert.That(Copies[^1], Does.EndWith($"-{OldVersion}.db"));
    }

    [Test]
    public async Task WithoutAnUpgradeThereIsNoCopy()
    {
        await StartAsync();
        await StartAsync();
        Assert.That(Directory.Exists(Backups), Is.False);
    }

    /// <summary>A database with an account, the way an earlier version left it.</summary>
    private async Task CreateOldDatabaseAsync()
    {
        await StartAsync(client => client.PostAsJsonAsync("/api/setup", TestServer.Account()));
        await using var db = Open();
        await db.GetService<IMigrator>().MigrateAsync(OldVersion);
    }

    private async Task StartAsync(Func<HttpClient, Task>? use = null)
    {
        var server = new TestServer(_folder);
        try
        {
            using var client = server.CreateClient();
            if (use is not null) await use(client);
        }
        finally
        {
            await server.StopAsync();
        }
    }

    private static async Task LogInAsync(HttpClient client) =>
        (await TestServer.LogInAsync(client, useCookie: true)).EnsureSuccessStatusCode();

    private void Restore(string copy)
    {
        SqliteConnection.ClearAllPools();
        File.Delete($"{Database}-wal");
        File.Delete($"{Database}-shm");
        File.Copy(copy, Database, overwrite: true);
    }

    private AppDb Open() => new(new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={Database};Pooling=False").Options);

    private async Task RunAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={Database};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string> ReadAsync(string file, string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={file};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync()) rows.Add(string.Join('|', Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i))));
        return string.Join('\n', rows);
    }
}
