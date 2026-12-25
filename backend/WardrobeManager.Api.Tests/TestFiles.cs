using System.Runtime.CompilerServices;

namespace WardrobeManager.Api.Tests;

/// <summary>Files in this project that the app's tests or types use too. `npm run api` in frontend/ updates them.</summary>
public static class TestFiles
{
    public static string PathTo(string file) => Path.Combine(Path.GetDirectoryName(ThisFile())!, file);

    public static async Task CompareAsync(string file, string expected)
    {
        var path = PathTo(file);
        expected = expected.ReplaceLineEndings("\n") + "\n";

        if (Environment.GetEnvironmentVariable("UPDATE_API_FILE") == "1") await File.WriteAllTextAsync(path, expected);
        Assert.That(File.Exists(path) ? await File.ReadAllTextAsync(path) : "", Is.EqualTo(expected),
            "The API changed. Raise the version in ApiVersion.cs, then run `npm run api` in frontend/.");
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
