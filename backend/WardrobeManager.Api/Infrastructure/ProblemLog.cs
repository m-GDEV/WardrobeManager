using System.Security.Claims;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Data;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>
/// Keeps the server's warnings and errors in the database, so the user can read them without opening Docker's log.
/// From .NET itself it only keeps errors, because its warnings are rarely about this app.
/// </summary>
public sealed class ProblemLog(TimeProvider time, IHttpContextAccessor requests) : ILoggerProvider
{
    private readonly TimeProvider _time = time;
    private readonly IHttpContextAccessor _requests = requests;

    // Something that keeps failing must not fill the memory.
    private readonly Channel<LogEntry> _waiting = Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropWrite });

    public ILogger CreateLogger(string category) => new Logger(this, category);

    public IAsyncEnumerable<LogEntry> ReadAsync(CancellationToken stop) => _waiting.Reader.ReadAllAsync(stop);

    public void Dispose() { }

    public static async Task SaveAsync(AppDb db, LogEntry entry, CancellationToken stop = default)
    {
        db.LogEntries.Add(entry);
        await db.SaveChangesAsync(stop);
        await db.LogEntries.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id).Skip(LogEntry.MaxEntries).ExecuteDeleteAsync(stop);
    }

    public static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];

    private sealed class Logger(ProblemLog log, string category) : ILogger
    {
        // Saving an entry uses the database. If that fails and gets logged too, it never ends.
        private readonly LogLevel _lowest =
            category == typeof(ProblemWriter).FullName || category.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ? LogLevel.None
            : category.StartsWith("WardrobeManager.", StringComparison.Ordinal) ? LogLevel.Warning
            : LogLevel.Error;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => level >= _lowest && level != LogLevel.None;

        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> describe)
        {
            if (!IsEnabled(level)) return;
            var text = describe(state, exception);
            var message = exception is null ? text : $"{text} {exception.Message}";
            var request = log._requests.HttpContext?.Request;
            var place = request is null ? "" : $"{request.Method} {request.Path}\n";
            var details = $"{place}{exception}".Trim();
            var user = request?.HttpContext.User is { Identity.IsAuthenticated: true } login ? login.FindFirstValue(ClaimTypes.NameIdentifier) : null;
            log._waiting.Writer.TryWrite(new LogEntry
            {
                Id = Guid.CreateVersion7(),
                UserId = Guid.TryParse(user, out var userId) ? userId : null,
                CreatedAt = log._time.GetUtcNow().UtcDateTime,
                Severity = level == LogLevel.Warning ? LogSeverity.Warning : LogSeverity.Error,
                Origin = LogOrigin.Backend,
                Message = Shorten(string.IsNullOrWhiteSpace(message) ? "Something went wrong." : message, LogEntry.MessageMaxLength),
                Details = details.Length == 0 ? null : Shorten(details, LogEntry.DetailsMaxLength),
            });
        }
    }
}

/// <summary>Saves what the log collected, one after the other, so that requests don't have to wait for it.</summary>
public sealed class ProblemWriter(ProblemLog log, IServiceScopeFactory scopes, ILogger<ProblemWriter> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await foreach (var entry in log.ReadAsync(stop))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await ProblemLog.SaveAsync(scope.ServiceProvider.GetRequiredService<AppDb>(), entry, stop);
            }
            catch (Exception problem) when (problem is not OperationCanceledException)
            {
                logger.LogError(problem, "A problem couldn't be saved in the database");
            }
        }
    }
}
