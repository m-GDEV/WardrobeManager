using System.Runtime.CompilerServices;

namespace WardrobeManager.Api.Tests.Integration;

public class ApiDescriptionTests
{
    /// <summary>
    /// The app's types are generated from backend/api.json, so it has to match the server.
    /// `npm run api` in frontend/ updates both.
    /// </summary>
    [Test]
    public async Task TheApiFileMatchesTheServer()
    {
        await using var server = new TestServer();
        var file = Path.Combine(Path.GetDirectoryName(ThisFile())!, "../../api.json");

        var description = (await server.CreateClient().GetStringAsync("/openapi/v1.json")).ReplaceLineEndings("\n") + "\n";

        if (Environment.GetEnvironmentVariable("UPDATE_API_FILE") == "1") await File.WriteAllTextAsync(file, description);
        Assert.That(File.Exists(file) ? await File.ReadAllTextAsync(file) : "", Is.EqualTo(description),
            "The API changed. Run `npm run api` in frontend/, and raise the version in ApiVersion.cs.");
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
