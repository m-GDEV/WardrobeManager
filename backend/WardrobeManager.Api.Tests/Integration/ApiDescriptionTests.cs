namespace WardrobeManager.Api.Tests.Integration;

public class ApiDescriptionTests
{
    /// <summary>The app's types and checks are generated from backend/api.json, so it has to match the server.</summary>
    [Test]
    public async Task TheApiFileMatchesTheServer()
    {
        await using var server = new TestServer();

        await TestFiles.CompareAsync("../api.json", await server.CreateClient().GetStringAsync("/openapi/v1.json"));
    }
}
