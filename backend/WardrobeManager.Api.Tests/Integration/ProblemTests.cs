using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WardrobeManager.Api.Data;
using WardrobeManager.Api.Features.Problems;

namespace WardrobeManager.Api.Tests.Integration;

public class ProblemTests
{
    private TestServer _server = null!;
    private HttpClient _client = null!;

    [SetUp]
    public async Task SetUp()
    {
        _server = new TestServer();
        _client = await _server.SetUpAndLogInAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    private async Task<Problem[]> ReadAsync() => (await _client.GetFromJsonAsync<Problem[]>("/api/problems", TestServer.Json))!;

    /// <summary>The server saves its own problems a moment later.</summary>
    private async Task<Problem[]> WaitForAsync(int count)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            var problems = await ReadAsync();
            if (problems.Length >= count || DateTime.UtcNow > until) return problems;
            await Task.Delay(20);
        }
    }

    [Test]
    public async Task ARequestThatFailsEndsUpInTheLogButNotInTheAnswer()
    {
        await using (var scope = _server.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AppDb>().Database.ExecuteSqlRawAsync("DROP TABLE PreferredCombinationItem");

        var response = await _client.GetAsync("/api/combinations");
        Assert.That((int)response.StatusCode, Is.EqualTo(500));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain("PreferredCombinationItem"));

        var problem = (await WaitForAsync(1)).Single();
        Assert.That((problem.Severity, problem.Origin), Is.EqualTo((LogSeverity.Error, LogOrigin.Backend)));
        Assert.That(problem.Message, Does.Contain("no such table"));
        Assert.That(problem.Details, Does.StartWith("GET /api/combinations\n").And.Contain("SqliteException"));

        await using var after = _server.Services.CreateAsyncScope();
        Assert.That((await after.ServiceProvider.GetRequiredService<AppDb>().LogEntries.SingleAsync()).UserId, Is.Not.Null);
    }

    [Test]
    public async Task OnlyKeepsWhatIsWorthReading()
    {
        var loggers = _server.Services.GetRequiredService<ILoggerFactory>();
        loggers.CreateLogger("WardrobeManager.Api.Test").LogInformation("All fine");
        loggers.CreateLogger("Microsoft.AspNetCore.Test").LogWarning("Not about this app");
        loggers.CreateLogger("Microsoft.EntityFrameworkCore.Test").LogError("Saving this could go on forever");
        loggers.CreateLogger("WardrobeManager.Api.Test").LogWarning("{Text}", new string('a', 10_000));

        var problem = (await WaitForAsync(1)).Single();
        Assert.That((problem.Severity, problem.Message.Length, problem.Details), Is.EqualTo((LogSeverity.Warning, LogEntry.MessageMaxLength, (string?)null)));
    }

    [Test]
    public async Task TheAppCanReportAProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/problems", new { severity = "error", message = " It broke. ", details = "at Closet" });
        Assert.That((int)response.StatusCode, Is.EqualTo(204));
        Assert.That((await ReadAsync()).Select(p => (p.Severity, p.Origin, p.Message, p.Details)), Is.EqualTo(new[] { (LogSeverity.Error, LogOrigin.Frontend, "It broke.", "at Closet") }));

        response = await _client.PostAsJsonAsync("/api/problems", new { severity = "terrible", message = "It broke." });
        Assert.That((int)response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task TheOldestEntriesGoFirst()
    {
        await using (var scope = _server.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var start = _server.Clock.GetUtcNow().UtcDateTime.AddDays(-1);
            db.LogEntries.AddRange(Enumerable.Range(0, LogEntry.MaxEntries).Select(i => new LogEntry { Id = Guid.NewGuid(), CreatedAt = start.AddSeconds(i), Message = $"Problem {i}" }));
            await db.SaveChangesAsync();
        }

        await _client.PostAsJsonAsync("/api/problems", new { severity = "info", message = "The newest" });

        await using var after = _server.Services.CreateAsyncScope();
        var messages = await after.ServiceProvider.GetRequiredService<AppDb>().LogEntries.OrderBy(e => e.CreatedAt).Select(e => e.Message).ToArrayAsync();
        Assert.That((messages.Length, messages[0], messages[^1]), Is.EqualTo((LogEntry.MaxEntries, "Problem 1", "The newest")));
    }

    [Test]
    public async Task StrangersCanNeitherReadNorWrite()
    {
        using var stranger = _server.CreateClient();
        Assert.That((int)(await stranger.GetAsync("/api/problems")).StatusCode, Is.EqualTo(401));
        Assert.That((int)(await stranger.PostAsJsonAsync("/api/problems", new { severity = "error", message = "Spam" })).StatusCode, Is.EqualTo(401));
        Assert.That(await ReadAsync(), Is.Empty);
    }
}
