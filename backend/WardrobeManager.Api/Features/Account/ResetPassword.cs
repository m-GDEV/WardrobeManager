using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Features.Account;

/// <summary>
/// Gives the account a new password when the old one is forgotten. It's a command and not an endpoint,
/// because being able to run commands on the server is what proves that it's yours.
/// </summary>
public static class ResetPassword
{
    public const string Command = "reset-password";

    // Without characters that look alike, because someone may have to type it on a phone.
    private const string Characters = "abcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>Returns the exit code of the command.</summary>
    public static async Task<int> RunAsync(IServiceProvider services, TextWriter output)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            await output.WriteLineAsync("The database isn't ready. Start the server first, then try again.");
            return 1;
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        if (await db.Users.SingleOrDefaultAsync() is not { } user)
        {
            await output.WriteLineAsync("This server has no account yet. Open the website to create it.");
            return 1;
        }

        var password = RandomNumberGenerator.GetString(Characters, 16);
        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        // Saves everything above too, and ends all logins.
        var result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
        {
            await output.WriteLineAsync("The password wasn't changed: " + result.Errors.First().Description);
            return 1;
        }

        await output.WriteLineAsync($"""
            Email:        {user.Email}
            New password: {password}

            Every device is logged out. Log in, then choose your own password in Settings.
            """);
        return 0;
    }
}
