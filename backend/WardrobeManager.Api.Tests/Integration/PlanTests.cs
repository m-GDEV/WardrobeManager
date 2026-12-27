using System.Net;
using System.Net.Http.Json;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Outfits;
using WardrobeManager.Api.Features.Plans;

namespace WardrobeManager.Api.Tests.Integration;

public class PlanTests
{
    private TestServer _server = null!;
    private HttpClient _client = null!;
    private Guid _shirt, _jeans, _boots;

    [SetUp]
    public async Task StartServer()
    {
        _server = new TestServer();
        _client = await _server.SetUpAndLogInAsync();
        _shirt = (await TestServer.UploadAsync(_client)).ItemId;
        _jeans = (await TestServer.UploadAsync(_client)).ItemId;
        _boots = (await TestServer.UploadAsync(_client)).ItemId;
    }

    [TearDown]
    public async Task StopServer()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    [Test]
    public async Task APlanKeepsItsOwnCopyOfTheOutfit()
    {
        var outfit = await SaveOutfitAsync("Friday", _shirt, _jeans);
        var id = await PlanAsync(new { date = "2026-12-25", outfitId = outfit });

        await _client.PutAsJsonAsync($"/api/outfits/{outfit}", new { name = "Weekend", itemIds = new[] { _boots } });
        var plan = await GetAsync(id);
        Assert.That((plan.Date, plan.CopiedFromOutfitId, plan.Name), Is.EqualTo((new DateOnly(2026, 12, 25), (Guid?)outfit, "Weekend")));
        Assert.That(plan.Items.Select(i => i.Id), Is.EquivalentTo(new[] { _shirt, _jeans }));

        await _client.DeleteAsync($"/api/outfits/{outfit}");
        plan = await GetAsync(id);
        Assert.That((plan.CopiedFromOutfitId, plan.Name, plan.Items.Length), Is.EqualTo(((Guid?)null, (string?)null, 2)));
    }

    [Test]
    public async Task ADayCanHaveSeveralOutfits()
    {
        var morning = await PlanAsync(new { date = "2026-12-25", itemIds = new[] { _shirt } });
        _server.Clock.Advance(TimeSpan.FromMinutes(1));
        var evening = await PlanAsync(new { date = "2026-12-25", itemIds = new[] { _jeans, _jeans } });
        await PlanAsync(new { date = "2026-12-27", itemIds = new[] { _boots } });
        var before = await PlanAsync(new { date = "2026-12-24", itemIds = new[] { _boots } });

        Assert.That((await ListAsync("2026-12-24", "2026-12-26")).Select(p => p.Id), Is.EqualTo(new[] { before, morning, evening }));

        Assert.That((await _client.PutAsJsonAsync($"/api/plans/{evening}/items", new { itemIds = new[] { _jeans, _boots } })).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await GetAsync(evening)).Items.Select(i => i.Id), Is.EquivalentTo(new[] { _jeans, _boots }));
        Assert.That((await _client.DeleteAsync($"/api/plans/{morning}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await ListAsync("2026-12-25", "2026-12-25"), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task APastPlanCountsAsWornUnlessItIsSkipped()
    {
        await PlanAsync(new { date = "2026-12-20", itemIds = new[] { _shirt } });
        await PlanAsync(new { date = "2026-12-20", itemIds = new[] { _shirt, _jeans } });
        var skipped = await PlanAsync(new { date = "2026-12-22", itemIds = new[] { _shirt } });
        await PlanAsync(new { date = "2026-12-25", itemIds = new[] { _shirt } });

        Assert.That(await WornAsync(_shirt, "2026-12-20"), Is.EqualTo((0, (DateOnly?)null)), "The day isn't over yet.");
        Assert.That(await WornAsync(_shirt, "2026-12-21"), Is.EqualTo((1, (DateOnly?)new DateOnly(2026, 12, 20))), "Twice on one day is one time.");
        Assert.That(await WornAsync(_shirt, "2026-12-25"), Is.EqualTo((2, (DateOnly?)new DateOnly(2026, 12, 22))));

        await _client.PutAsJsonAsync($"/api/plans/{skipped}/skipped", new { isSkipped = true });
        Assert.That((await GetAsync(skipped)).IsSkipped);
        Assert.That(await WornAsync(_shirt, "2026-12-26"), Is.EqualTo((2, (DateOnly?)new DateOnly(2026, 12, 25))));
        Assert.That(await WornAsync(_boots, "2026-12-26"), Is.EqualTo((0, (DateOnly?)null)));
        Assert.That((await ItemAsync(_shirt, "2026-12-26")).Days, Is.EqualTo(3));

        await _client.DeleteAsync($"/api/items/{_boots}");
        var all = (await _client.GetFromJsonAsync<ItemDetails[]>("/api/items/details?today=2026-12-26", TestServer.Json))!;
        Assert.That(all.Select(i => (i.Id, i.TimesWorn)), Is.EquivalentTo(new[] { (_shirt, 2), (_jeans, 1) }), "The whole closet at once says the same.");
    }

    [Test]
    public async Task DeletingAnItemForeverRemovesItFromTheHistory()
    {
        Guid both = await PlanAsync(new { date = "2026-12-20", itemIds = new[] { _shirt, _jeans } }), alone = await PlanAsync(new { date = "2026-12-21", itemIds = new[] { _shirt } });
        await _client.DeleteAsync($"/api/items/{_shirt}");
        Assert.That((await GetAsync(both)).Items.Single(i => i.Id == _shirt).DeletedAt, Is.Not.Null);

        await _client.DeleteAsync($"/api/items/{_shirt}/forever");
        Assert.That((await GetAsync(both)).Items.Select(i => i.Id), Is.EqualTo(new[] { _jeans }));
        Assert.That((await _client.GetAsync($"/api/plans/{alone}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task BadPlansAreRefused()
    {
        var outfit = await SaveOutfitAsync(null, _shirt);
        await _client.DeleteAsync($"/api/items/{_boots}");
        object[] bad =
        [
            new { date = "2026-12-25" },
            new { date = "2026-12-25", itemIds = Array.Empty<Guid>() },
            new { date = "2026-12-25", itemIds = new[] { _shirt }, outfitId = outfit },
            new { date = "2026-12-25", itemIds = new[] { _boots } },
            new { date = "2026-12-25", itemIds = new[] { Guid.NewGuid() } },
            new { date = "2026-12-25", outfitId = Guid.NewGuid() },
            new { date = "2026-02-30", itemIds = new[] { _shirt } },
            new { itemIds = new[] { _shirt } },
        ];
        foreach (var plan in bad) Assert.That((await _client.PostAsJsonAsync("/api/plans", plan)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), plan.ToString());

        for (var i = 0; i < 10; i++) await PlanAsync(new { date = "2026-12-25", outfitId = outfit });
        Assert.That(await TestServer.GetProblemFieldAsync(await _client.PostAsJsonAsync("/api/plans", new { date = "2026-12-25", outfitId = outfit })), Is.EqualTo("Date"));

        foreach (var days in new[] { "from=2026-12-25&to=2026-12-24", "from=2026-01-01&to=2026-12-31", "from=2026-12-25" })
            Assert.That((await _client.GetAsync($"/api/plans?{days}")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), days);
        using var stranger = _server.CreateClient();
        Assert.That((await stranger.GetAsync("/api/plans?from=2026-12-25&to=2026-12-25")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private async Task<Guid> PlanAsync(object plan)
    {
        var response = await _client.PostAsJsonAsync("/api/plans", plan);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return (await response.Content.ReadFromJsonAsync<PlannedOutfitId>())!.Id;
    }

    private async Task<Guid> SaveOutfitAsync(string? name, params Guid[] itemIds) =>
        (await (await _client.PostAsJsonAsync("/api/outfits", new { name, itemIds })).Content.ReadFromJsonAsync<SavedOutfit>())!.Id;

    private async Task<PlanDetails> GetAsync(Guid id) => (await _client.GetFromJsonAsync<PlanDetails>($"/api/plans/{id}", TestServer.Json))!;
    private async Task<PlanDetails[]> ListAsync(string from, string to) => (await _client.GetFromJsonAsync<PlanDetails[]>($"/api/plans?from={from}&to={to}", TestServer.Json))!;
    private async Task<ItemDetails> ItemAsync(Guid id, string today) => (await _client.GetFromJsonAsync<ItemDetails>($"/api/items/{id}?today={today}", TestServer.Json))!;

    private async Task<(int, DateOnly?)> WornAsync(Guid id, string today)
    {
        var item = await ItemAsync(id, today);
        return (item.TimesWorn, item.LastWorn);
    }
}
