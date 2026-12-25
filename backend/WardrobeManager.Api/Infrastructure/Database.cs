using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Backgrounds;

namespace WardrobeManager.Api.Infrastructure;

public static class Database
{
    public static void AddDatabase(this WebApplicationBuilder builder)
    {
        var folder = Path.GetFullPath(builder.Configuration["DataFolder"] ?? "data", builder.Environment.ContentRootPath);
        Directory.CreateDirectory(folder);

        builder.Services.AddDbContext<AppDb>(o => o.UseSqlite($"Data Source={Path.Combine(folder, "wardrobe.db")}"));

        builder.Services.AddSingleton(_ => new PhotoStore(folder));
        builder.Services.AddSingleton<PhotoReader>();
        builder.Services.AddSingleton<ClothesFinder>();
        builder.Services.AddSingleton<BackgroundRemover>();
        builder.Services.AddHostedService(services => services.GetRequiredService<BackgroundRemover>());

        // Logins are encrypted with these keys. Without a fixed place, every restart or new container logs everyone out.
        builder.Services.AddDataProtection()
            .SetApplicationName("wardrobe")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(folder, "keys")));
    }

    /// <summary>Brings the database to this server's version. It never starts without a good copy of the old one.</summary>
    public static async Task UpgradeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var backup = new DatabaseBackup(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());

        string[] applied;
        try
        {
            applied = [.. await db.Database.GetAppliedMigrationsAsync()];
        }
        catch (SqliteException problem)
        {
            throw new DatabaseProblemException($"The database can't be read. {backup.HowToRestore()}", problem);
        }

        var known = db.Database.GetMigrations().ToArray();
        if (applied.Except(known).LastOrDefault() is { } newer)
            throw new DatabaseProblemException($"A newer server has used this database ({newer}). Update the server. Nothing was changed.");

        if (applied.Length == known.Length)
        {
            backup.Finish();
            return;
        }

        // A new database has nothing to lose.
        var copy = applied.Length == 0 ? null : backup.Make(applied[^1]);
        try
        {
            await db.Database.MigrateAsync();
            await StartingLists.AddMissingAsync(db, app.Services.GetRequiredService<TimeProvider>().GetUtcNow());
        }
        catch (Exception problem)
        {
            throw new DatabaseProblemException($"The database upgrade failed. {backup.HowToRestore(copy)}", problem);
        }

        backup.Finish();
        if (copy is not null) app.Logger.LogInformation("The database was upgraded. The old one is in {Copy}", copy);
    }
}
