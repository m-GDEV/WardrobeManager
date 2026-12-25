using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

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

        // Logins are encrypted with these keys. Without a fixed place, every restart or new container logs everyone out.
        builder.Services.AddDataProtection()
            .SetApplicationName("wardrobe")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(folder, "keys")));
    }

    public static async Task UpgradeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();
    }
}
