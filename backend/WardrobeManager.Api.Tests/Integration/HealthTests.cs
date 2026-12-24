using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WardrobeManager.Api.Tests.Integration;

public class HealthTests
{
    [Test]
    public async Task ServerStartsAndSaysItIsHealthy()
    {
        await using var server = new WebApplicationFactory<Program>();
        using var client = server.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
