using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>Stops the server, because running on would put data at risk.</summary>
public class DatabaseProblemException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>Copies the database before an upgrade. Photos aren't in the copy, because an upgrade never changes them.</summary>
public sealed class DatabaseBackup
{
    public const int CopiesToKeep = 5;

    private readonly SqliteConnection _database;
    private readonly TimeProvider _time;
    private readonly string _folder;
    private readonly string _unfinishedUpgrade;

    public DatabaseBackup(AppDb db, TimeProvider time)
    {
        _database = (SqliteConnection)db.Database.GetDbConnection();
        _time = time;
        _folder = Path.Combine(Path.GetDirectoryName(_database.DataSource)!, "backups");
        _unfinishedUpgrade = Path.Combine(_folder, "unfinished-upgrade.txt");
    }

    /// <summary>Returns the path of the copy.</summary>
    /// <param name="version">The last migration in the database.</param>
    public string Make(string version)
    {
        try
        {
            Directory.CreateDirectory(_folder);

            // Docker keeps restarting a server that stops. The copy from before the first attempt is still the right one.
            if (File.Exists(_unfinishedUpgrade) && File.ReadAllText(_unfinishedUpgrade) is var earlier && File.Exists(earlier))
                return earlier;

            // The time comes first, so sorting by name also sorts by age.
            var copy = Path.Combine(_folder, $"{_time.GetUtcNow():yyyy-MM-dd-HHmmss}-{version}.db");
            var unfinished = Path.Combine(_folder, "unfinished-copy.tmp");
            CopyTo(unfinished);
            File.Move(unfinished, copy, overwrite: false);
            File.WriteAllText(_unfinishedUpgrade, copy);
            return copy;
        }
        catch (Exception problem) when (problem is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new DatabaseProblemException(
                $"The database couldn't be copied, so it wasn't upgraded. Nothing was changed. Reason: {problem.Message}", problem);
        }
    }

    /// <summary>Call this when the database is up to date. Only then can older copies go.</summary>
    public void Finish()
    {
        if (!File.Exists(_unfinishedUpgrade)) return;
        File.Delete(_unfinishedUpgrade);
        foreach (var old in Directory.GetFiles(_folder, "*.db").Order(StringComparer.Ordinal).SkipLast(CopiesToKeep)) File.Delete(old);
    }

    public string HowToRestore(string? copy = null) =>
        $"To go back: stop the server, delete {_database.DataSource}-wal and {_database.DataSource}-shm if they exist, "
        + $"replace {_database.DataSource} with {copy ?? $"the newest copy in {_folder}"}, and start the server version you used before.";

    private void CopyTo(string file)
    {
        foreach (var leftover in (string[])[file, $"{file}-wal", $"{file}-shm"]) File.Delete(leftover);

        using var copy = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString());
        copy.Open();
        _database.Open();
        try
        {
            // Unlike copying the file, this includes changes that SQLite still keeps in a second file.
            _database.BackupDatabase(copy);
        }
        finally
        {
            _database.Close();
        }

        using var check = copy.CreateCommand();
        check.CommandText = "PRAGMA integrity_check";
        if (check.ExecuteScalar() is not "ok") throw new IOException("The copy is damaged, so the database probably is too.");
    }
}
