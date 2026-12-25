using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Items;
using WardrobeManager.Api.Features.Photos;

namespace WardrobeManager.Api.Tests.Integration;

public class ItemTests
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
    public async Task ADeletedItemCanBeRestoredWithEverything()
    {
        var photo = await TestServer.UploadAsync(_client);
        await ExpectAsync(204, _client.PutAsJsonAsync($"/api/items/{photo.ItemId}", new { name = "Coat", notes = "Warm", colourIds = Array.Empty<Guid>(), seasonIds = Array.Empty<Guid>() }));
        await ExpectAsync(204, _client.PutAsJsonAsync($"/api/items/{photo.ItemId}/favourite", new { isFavourite = true }));
        var before = await GetAsync(photo.ItemId);
        Assert.That((before.Name, before.Notes, before.IsFavourite, before.DeletedAt), Is.EqualTo(("Coat", "Warm", true, (DateTime?)null)));

        await ExpectAsync(204, _client.DeleteAsync($"/api/items/{photo.ItemId}"));
        Assert.That(await ListAsync("/api/items"), Is.Empty);
        Assert.That((await ListAsync("/api/items/deleted")).Single().DeletedAt, Is.EqualTo(_server.Clock.GetUtcNow().UtcDateTime));
        await ExpectAsync(200, _client.GetAsync($"/api/photos/{photo.PhotoId}/small"));

        await ExpectAsync(204, _client.PostAsync($"/api/items/{photo.ItemId}/restore", null));
        Assert.That(await ListAsync("/api/items/deleted"), Is.Empty);
        Assert.That((await ListAsync("/api/items")).Single().IsFavourite);
        Assert.That((await GetAsync(photo.ItemId)).Notes, Is.EqualTo("Warm"));
    }

    [Test]
    public async Task SomethingTheUserIsThinkingOfBuyingIsNotInTheCloset()
    {
        var coat = (await TestServer.UploadAsync(_client, isConsidering: true)).ItemId;
        Assert.That(await ListAsync("/api/items"), Is.Empty);
        Assert.That((await ListAsync("/api/items/considering")).Single().Id, Is.EqualTo(coat));
        Assert.That((await GetAsync(coat)).Ownership, Is.EqualTo(OwnershipStatus.Considering));
        await ExpectAsync(400, _client.PostAsJsonAsync("/api/outfits", new { itemIds = new[] { coat } }));
        await ExpectAsync(400, _client.PostAsJsonAsync("/api/plans", new { date = "2026-12-25", itemIds = new[] { coat } }));
        await ExpectAsync(400, _client.PostAsJsonAsync("/api/combinations", new { itemIds = new[] { coat, (await TestServer.UploadAsync(_client)).ItemId } }));

        // Skipping it can be undone, and then the user is thinking of it again.
        await ExpectAsync(204, _client.DeleteAsync($"/api/items/{coat}"));
        await ExpectAsync(404, _client.PostAsync($"/api/items/{coat}/bought", null));
        Assert.That(await ListAsync("/api/items/considering"), Is.Empty);
        await ExpectAsync(204, _client.PostAsync($"/api/items/{coat}/restore", null));
        Assert.That(await ListAsync("/api/items/considering"), Has.Length.EqualTo(1));

        await ExpectAsync(204, _client.PostAsync($"/api/items/{coat}/bought", null));
        Assert.That(await ListAsync("/api/items/considering"), Is.Empty);
        Assert.That((await ListAsync("/api/items")).Select(i => i.Id), Does.Contain(coat));
        await ExpectAsync(200, _client.PostAsJsonAsync("/api/outfits", new { itemIds = new[] { coat } }));
        await ExpectAsync(404, _client.PostAsync($"/api/items/{Guid.NewGuid()}/bought", null));
    }

    [Test]
    public async Task DeletingForeverNeedsDeletingFirstAndRemovesTheFiles()
    {
        var photo = await TestServer.UploadAsync(_client);
        var other = await TestServer.UploadAsync(_client);
        await ExpectAsync(409, _client.DeleteAsync($"/api/items/{photo.ItemId}/forever"));
        await ExpectAsync(200, _client.GetAsync($"/api/photos/{photo.PhotoId}/original"));

        await ExpectAsync(204, _client.DeleteAsync($"/api/items/{photo.ItemId}"));
        await ExpectAsync(204, _client.DeleteAsync($"/api/items/{photo.ItemId}/forever"));

        await ExpectAsync(404, _client.GetAsync($"/api/items/{photo.ItemId}"));
        Assert.That(PhotoFolders(), Is.EqualTo(new[] { other.PhotoId.ToString() }));
    }

    [Test]
    public async Task AnItemCanHaveSeveralPhotos()
    {
        var first = await TestServer.UploadAsync(_client);
        var uploadId = Guid.NewGuid();
        var second = await AddPhotoAsync(first.ItemId, uploadId);
        Assert.That(await AddPhotoAsync(first.ItemId, uploadId), Is.EqualTo(second), "Sending it again doesn't add it twice.");
        var third = await AddPhotoAsync(first.ItemId);
        Assert.That(second.ItemId, Is.EqualTo(first.ItemId));
        Assert.That(await PhotosAsync(first.ItemId), Is.EqualTo(new[] { first.PhotoId, second.PhotoId, third.PhotoId }));

        await ExpectAsync(204, _client.PutAsJsonAsync($"/api/items/{first.ItemId}/photos", new { photoIds = new[] { third.PhotoId, first.PhotoId, second.PhotoId } }));
        Assert.That((await ListAsync("/api/items")).Single().PhotoId, Is.EqualTo(third.PhotoId));

        await ExpectAsync(204, _client.DeleteAsync($"/api/photos/{third.PhotoId}"));
        Assert.That((await ListAsync("/api/items")).Single().PhotoId, Is.EqualTo(first.PhotoId));
        Assert.That(PhotoFolders(), Is.EquivalentTo(new[] { first.PhotoId.ToString(), second.PhotoId.ToString() }));

        await ExpectAsync(204, _client.DeleteAsync($"/api/photos/{first.PhotoId}"));
        await ExpectAsync(409, _client.DeleteAsync($"/api/photos/{second.PhotoId}"));
        Assert.That(await PhotosAsync(first.ItemId), Is.EqualTo(new[] { second.PhotoId }));
    }

    [Test]
    public async Task AWrongPhotoOrderIsRefused()
    {
        var first = await TestServer.UploadAsync(_client);
        var second = await AddPhotoAsync(first.ItemId);
        var other = await TestServer.UploadAsync(_client);

        foreach (var ids in new Guid[][] { [first.PhotoId], [first.PhotoId, first.PhotoId], [first.PhotoId, other.PhotoId], [first.PhotoId, second.PhotoId, other.PhotoId] })
            Assert.That(await TestServer.GetProblemFieldAsync(await _client.PutAsJsonAsync($"/api/items/{first.ItemId}/photos", new { photoIds = ids })), Is.EqualTo("PhotoIds"));
        Assert.That(await PhotosAsync(first.ItemId), Is.EqualTo(new[] { first.PhotoId, second.PhotoId }));
    }

    [Test]
    public async Task SomeoneElsesItemDoesNotExist()
    {
        var photo = await TestServer.UploadAsync(_client);
        var second = await AddPhotoAsync(photo.ItemId);
        await ExpectAsync(204, _client.DeleteAsync($"/api/items/{photo.ItemId}"));
        await GiveEverythingToSomeoneElseAsync();

        var item = $"/api/items/{photo.ItemId}";
        await ExpectAsync(404, _client.GetAsync(item));
        await ExpectAsync(404, _client.DeleteAsync(item));
        await ExpectAsync(404, _client.DeleteAsync($"{item}/forever"));
        await ExpectAsync(404, _client.PostAsync($"{item}/restore", null));
        await ExpectAsync(404, _client.PutAsJsonAsync($"{item}/favourite", new { isFavourite = true }));
        await ExpectAsync(404, _client.PutAsJsonAsync($"{item}/photos", new { photoIds = new[] { photo.PhotoId, second.PhotoId } }));
        await ExpectAsync(404, _client.DeleteAsync($"/api/photos/{photo.PhotoId}"));
        await ExpectAsync(404, SendPhotoAsync(photo.ItemId, Guid.NewGuid()));
        Assert.That(await ListAsync("/api/items/deleted"), Is.Empty);
        Assert.That(PhotoFolders(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task AnItemNeedsReviewUntilEverythingIsFilledIn()
    {
        var item = (await TestServer.UploadAsync(_client)).ItemId;
        var lists = JsonNode.Parse(await _client.GetStringAsync("/api/lists"))!;
        Guid First(string list) => lists[list]![0]!["id"]!.GetValue<Guid>();
        var full = new Dictionary<string, object?>
        {
            ["name"] = "Coat", ["size"] = "M", ["categoryId"] = First("categories"), ["colourIds"] = new[] { First("colours") }, ["seasonIds"] = new[] { First("seasons") },
        };

        foreach (var missing in full.Keys)
        {
            var details = new Dictionary<string, object?>(full) { [missing] = missing.EndsWith("Ids") ? Array.Empty<Guid>() : null };
            await ExpectAsync(204, _client.PutAsJsonAsync($"/api/items/{item}", details));
            Assert.That((await ListAsync("/api/items")).Single().NeedsReview, Is.True, missing);
        }

        await ExpectAsync(204, _client.PutAsJsonAsync("/api/items/complete", new { itemIds = new[] { item }, isComplete = true }));
        Assert.That((await ListAsync("/api/items")).Single().NeedsReview, Is.False);
        await ExpectAsync(204, _client.PutAsJsonAsync("/api/items/complete", new { itemIds = new[] { item }, isComplete = false }));
        Assert.That((await ListAsync("/api/items")).Single().NeedsReview, Is.True);
        await ExpectAsync(204, _client.PutAsJsonAsync($"/api/items/{item}", full));
        Assert.That((await ListAsync("/api/items")).Single().NeedsReview, Is.False);
    }

    [Test]
    public async Task ManyItemsGetATypeTogetherOrNotAtAll()
    {
        Guid[] items = [(await TestServer.UploadAsync(_client)).ItemId, (await TestServer.UploadAsync(_client)).ItemId];
        var type = JsonNode.Parse(await _client.GetStringAsync("/api/lists"))!["categories"]![0]!["id"]!.GetValue<Guid>();
        Task<HttpResponseMessage> SetAsync(Guid[] itemIds, Guid categoryId) => _client.PutAsJsonAsync("/api/items/type", new { itemIds, categoryId });

        Assert.That(await TestServer.GetProblemFieldAsync(await SetAsync([.. items, Guid.NewGuid()], type)), Is.EqualTo("ItemIds"));
        Assert.That(await TestServer.GetProblemFieldAsync(await SetAsync(items, Guid.NewGuid())), Is.EqualTo("CategoryId"));
        Assert.That((await ListAsync("/api/items")).Select(i => i.CategoryId), Is.All.Null);

        await ExpectAsync(204, SetAsync([.. items, items[0]], type));
        Assert.That((await ListAsync("/api/items")).Select(i => i.CategoryId), Is.All.EqualTo(type));

        await GiveEverythingToSomeoneElseAsync();
        Assert.That(await TestServer.GetProblemFieldAsync(await SetAsync(items, type)), Is.EqualTo("ItemIds"));
        Assert.That(await TestServer.GetProblemFieldAsync(await _client.PutAsJsonAsync("/api/items/complete", new { itemIds = items, isComplete = true })), Is.EqualTo("ItemIds"));
    }

    private static async Task ExpectAsync(int status, Task<HttpResponseMessage> sending)
    {
        var response = await sending;
        Assert.That(response.StatusCode, Is.EqualTo((HttpStatusCode)status), $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri} {await response.Content.ReadAsStringAsync()}");
    }

    private async Task<HttpResponseMessage> SendPhotoAsync(Guid itemId, Guid uploadId)
    {
        using var body = new ByteArrayContent(await File.ReadAllBytesAsync(TestFiles.PathTo("Photos/transparent.png")));
        body.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return await _client.PutAsync($"/api/uploads/{uploadId}?itemId={itemId}&allowDuplicate=true", body);
    }

    private async Task<UploadedPhoto> AddPhotoAsync(Guid itemId, Guid? uploadId = null)
    {
        var response = await SendPhotoAsync(itemId, uploadId ?? Guid.NewGuid());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<UploadedPhoto>())!;
    }

    private async Task<ItemSummary[]> ListAsync(string address) => (await _client.GetFromJsonAsync<ItemSummary[]>(address, TestServer.Json))!;
    private async Task<ItemDetails> GetAsync(Guid id) => (await _client.GetFromJsonAsync<ItemDetails>($"/api/items/{id}", TestServer.Json))!;
    private async Task<Guid[]> PhotosAsync(Guid id) => [.. (await GetAsync(id)).Photos.Select(p => p.Id)];
    private string[] PhotoFolders() =>
        [.. Directory.GetDirectories(Path.Combine(_server.DataFolder, "photos")).Select(d => Path.GetFileName(d)!).Where(name => name != "unfinished")];

    private async Task GiveEverythingToSomeoneElseAsync()
    {
        await using var scope = _server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var other = new User { Name = "Other", UserName = "other@example.com", Email = "other@example.com" };
        db.Users.Add(other);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"PRAGMA foreign_keys = OFF; UPDATE Item SET UserId = {other.Id}; UPDATE ItemPhoto SET UserId = {other.Id}; PRAGMA foreign_keys = ON;");
    }
}
