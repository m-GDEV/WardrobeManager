namespace WardrobeManager.Api.Data;

public enum LogSeverity { Info, Warning, Error }

public enum LogOrigin { Frontend, Backend }

/// <summary>Something that went wrong. Without a user, nobody was logged in at that moment.</summary>
public class LogEntry
{
    public const int MessageMaxLength = 500;
    public const int DetailsMaxLength = 8000;

    /// <summary>The oldest go first, so the log can't fill the disk.</summary>
    public const int MaxEntries = 1000;

    public Guid Id { get; init; }
    public Guid? UserId { get; init; }
    public DateTime CreatedAt { get; init; }
    public LogSeverity Severity { get; init; }
    public LogOrigin Origin { get; init; }
    public required string Message { get; init; }

    /// <summary>Where in the code it happened.</summary>
    public string? Details { get; init; }
}
