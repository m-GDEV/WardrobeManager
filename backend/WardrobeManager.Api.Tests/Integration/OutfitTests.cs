using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Combinations;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Outfits;

namespace WardrobeManager.Api.Tests.Integration;

public class OutfitTests
{
    private TestServer _server = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task StartServer()
    {
        _server = new TestServer();
        _client = await _server.SetUpAndLogInAsync();
    }

    [TearDown]
    public async Task StopServer()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    [Test]
    public async Task AnOutfitCanBeSavedChangedAndDeleted()
    {
        Guid shirt = await AddItemAsync(), jeans = await AddItemAsync(), boots = await AddItemAsync();

        var id = await SaveAsync(" Friday ", shirt, jeans, jeans);
        var saved = await GetAsync(id);
        Assert.That(saved.Name, Is.EqualTo("Friday"));
        Assert.That(saved.Items.Select(i => i.Id), Is.EquivalentTo(new[] { shirt, jeans }));

        var change = await _client.PutAsJsonAsync($"/api/outfits/{id}", new { name = " ", itemIds = new[] { shirt, boots } });
        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var changed = (await ListAsync()).Single();
        Assert.That((changed.Id, changed.Name), Is.EqualTo((id, (string?)null)));
        Assert.That(changed.Items.Select(i => i.Id), Is.EquivalentTo(new[] { shirt, boots }));

        Assert.That((await _client.DeleteAsync($"/api/outfits/{id}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await ListAsync(), Is.Empty);
        Assert.That((await _client.GetAsync($"/api/items/{shirt}")).StatusCode, Is.EqualTo(HttpStatusCode.OK), "The clothes stay.");
    }

    [Test]
    public async Task ADeletedItemStaysInItsOutfitsUntilItIsGoneForever()
    {
        Guid shirt = await AddItemAsync(), jeans = await AddItemAsync(), boots = await AddItemAsync();
        Guid both = await SaveAsync(null, shirt, jeans), alone = await SaveAsync(null, shirt);
        await _client.DeleteAsync($"/api/items/{shirt}");

        Assert.That((await GetAsync(both)).Items.Single(i => i.Id == shirt).DeletedAt, Is.Not.Null);
        Assert.That((await _client.GetFromJsonAsync<ItemDetails>($"/api/items/{shirt}", TestServer.Json))!.Outfits, Is.EqualTo(2));
        Assert.That((await _client.PutAsJsonAsync($"/api/outfits/{both}", new { itemIds = new[] { shirt, boots } })).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await TestServer.GetProblemFieldAsync(await _client.PostAsJsonAsync("/api/outfits", new { itemIds = new[] { shirt } })), Is.EqualTo("ItemIds"));

        await _client.DeleteAsync($"/api/items/{shirt}/forever");
        Assert.That((await GetAsync(both)).Items.Select(i => i.Id), Is.EqualTo(new[] { boots }));
        Assert.That((await _client.GetAsync($"/api/outfits/{alone}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "It had nothing left.");
    }

    [Test]
    public async Task ClothesThatGoWellTogetherAreRemembered()
    {
        Guid shirt = await AddItemAsync(), jeans = await AddItemAsync(), boots = await AddItemAsync();
        Task<HttpResponseMessage> Save(params Guid[] itemIds) => _client.PostAsJsonAsync("/api/combinations", new { itemIds });
        async Task<Combination[]> List() => (await _client.GetFromJsonAsync<Combination[]>("/api/combinations"))!;

        var pair = (await (await Save(shirt, jeans)).Content.ReadFromJsonAsync<Combination>())!;
        await Save(shirt, jeans, boots);
        Assert.That((await (await Save(jeans, shirt)).Content.ReadFromJsonAsync<Combination>())!.Id, Is.EqualTo(pair.Id), "It's there already.");
        Assert.That((await List()).Select(c => c.ItemIds.Length), Is.EquivalentTo(new[] { 2, 3 }));

        Assert.That((await Save(shirt)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TestServer.GetProblemFieldAsync(await Save(shirt, shirt)), Is.EqualTo("ItemIds"));
        Assert.That(await TestServer.GetProblemFieldAsync(await Save(shirt, Guid.NewGuid())), Is.EqualTo("ItemIds"));

        await _client.DeleteAsync($"/api/items/{jeans}");
        await _client.DeleteAsync($"/api/items/{jeans}/forever");
        var left = (await List()).Single();
        Assert.That(left.ItemIds, Is.EquivalentTo(new[] { shirt, boots }), "The pair had only one item left.");
        Assert.That((await _client.DeleteAsync($"/api/combinations/{left.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await List(), Is.Empty);
    }

    [Test]
    public async Task BadOutfitsAreRefused()
    {
        var shirt = await AddItemAsync();
        object[] bad =
        [
            new { name = "Nothing" },
            new { itemIds = Array.Empty<Guid>() },
            new { itemIds = new[] { Guid.NewGuid() } },
            new { itemIds = new[] { shirt }, name = new string('a', 101) },
            new { itemIds = Enumerable.Range(0, 31).Select(_ => Guid.NewGuid()) },
        ];
        foreach (var outfit in bad) Assert.That((await _client.PostAsJsonAsync("/api/outfits", outfit)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ListAsync(), Is.Empty);
    }

    [Test]
    public async Task OutfitsNeedALogin()
    {
        using var stranger = _server.CreateClient();
        foreach (var path in new[] { "/api/outfits", $"/api/outfits/{Guid.NewGuid()}" })
            Assert.That((await stranger.GetAsync(path)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task TheDatabaseRefusesSomeoneElsesItem()
    {
        var shirt = await AddItemAsync();
        using var scope = _server.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var stranger = new User { Name = "Alex", UserName = "alex@example.com" };
        db.Add(stranger);
        await db.SaveChangesAsync();
        var outfit = new Outfit { Id = Guid.NewGuid(), UserId = stranger.Id };
        outfit.Items.Add(new OutfitItem { ItemId = shirt, UserId = stranger.Id });
        db.Add(outfit);
        Assert.That(async () => await db.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>().With.InnerException.Message.Contains("FOREIGN KEY"));
    }

    private async Task<Guid> AddItemAsync() => (await TestServer.UploadAsync(_client)).ItemId;

    private async Task<Guid> SaveAsync(string? name, params Guid[] itemIds) =>
        (await (await _client.PostAsJsonAsync("/api/outfits", new { name, itemIds })).Content.ReadFromJsonAsync<SavedOutfit>())!.Id;

    private async Task<OutfitDetails> GetAsync(Guid id) => (await _client.GetFromJsonAsync<OutfitDetails>($"/api/outfits/{id}", TestServer.Json))!;
    private async Task<OutfitDetails[]> ListAsync() => (await _client.GetFromJsonAsync<OutfitDetails[]>("/api/outfits", TestServer.Json))!;
}
