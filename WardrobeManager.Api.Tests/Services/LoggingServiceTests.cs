using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories;
using WardrobeManager.Api.Repositories.Interfaces;
using WardrobeManager.Api.Services.Implementation;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Services;

public class LoggingServiceTests
{
    private Mock<IGenericRepository<Log>> _mockRepo;
    private FakeLogger<LoggingService> _fakeLogger;
    private DatabaseContext _context;
    private LoggingService _service;

    [SetUp]
    public void Setup()
    {
        // Re-initialize the mocks so they have 0 recorded calls for every test
        _mockRepo = new Mock<IGenericRepository<Log>>();
        _fakeLogger = new FakeLogger<LoggingService>();

        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new DatabaseContext(options);

        // Inject the fresh mocks
        _service = new LoggingService(_mockRepo.Object, _fakeLogger, _context);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
    }

    [Test]
    public async Task CreateDatabaseAndConsoleLog_WhenError_LogsCorrectLevel()
    {
        // Arrange
        var log = new Log
        (
            "Database Crash",
            "Connection timed out",
            LogType.Error,
            LogOrigin.Unknown
        );

        // Act
        await _service.CreateDatabaseAndConsoleLog(log);

        // Assert - 1. Repository logic (Using Moq)
        _mockRepo.Verify(r => r.CreateAsync(log), Times.Once);
        _mockRepo.Verify(r => r.SaveAsync(), Times.Once);

        // Assert - 2. Logging logic (Using FakeLogger)
        var latestLog = _fakeLogger.Collector.LatestRecord;

        using (new AssertionScope())
        {
            latestLog.Should().NotBeNull();
            latestLog.Level.Should().Be(LogLevel.Error);
            latestLog.Message.Should().Contain("Database Crash");
        }
    }
    
    [Test]
    public async Task CreateDatabaseAndConsoleLog_WhenInformation_LogsCorrectLevel()
    {
        // Arrange
        var log = new Log
        (
            "Database Crash",
            "Connection timed out",
            LogType.Info,
            LogOrigin.Unknown
        );

        // Act
        await _service.CreateDatabaseAndConsoleLog(log);

        // Assert - 1. Repository logic (Using Moq)
        _mockRepo.Verify(r => r.CreateAsync(log), Times.Once);
        _mockRepo.Verify(r => r.SaveAsync(), Times.Once);

        // Assert - 2. Logging logic (Using FakeLogger)
        var latestLog = _fakeLogger.Collector.LatestRecord;

        using (new AssertionScope())
        {
            latestLog.Should().NotBeNull();
            latestLog.Level.Should().Be(LogLevel.Information);
            latestLog.Message.Should().Contain("Database Crash");
        }
    }

    #region GetRecentExceptionsAsync

    [Test]
    public async Task GetRecentExceptionsAsync_ReturnsOnlyExceptionsNewestFirst()
    {
        // Arrange
        var now = DateTime.UtcNow;
        _context.Logs.AddRange(
            new Log("Info", "info", LogType.Info, LogOrigin.Backend) { Created = now.AddMinutes(-3) },
            new Log("Old crash", "old", LogType.UncaughtException, LogOrigin.Backend) { Created = now.AddMinutes(-2) },
            new Log("Request", "req", LogType.RequestLog, LogOrigin.Backend) { Created = now.AddMinutes(-1) },
            new Log("New crash", "new", LogType.UncaughtException, LogOrigin.Frontend) { Created = now });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetRecentExceptionsAsync();

        // Assert
        result.Select(l => l.Title).Should().Equal("New crash", "Old crash");
    }

    [Test]
    public async Task GetRecentExceptionsAsync_WhenMoreThan100Exist_ReturnsNewest100()
    {
        // Arrange
        var now = DateTime.UtcNow;
        for (var i = 0; i < 105; i++)
        {
            _context.Logs.Add(new Log($"Crash {i}", "boom", LogType.UncaughtException, LogOrigin.Backend)
            {
                Created = now.AddMinutes(i)
            });
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetRecentExceptionsAsync();

        // Assert
        using (new AssertionScope())
        {
            result.Should().HaveCount(100);
            result.First().Title.Should().Be("Crash 104");
            result.Last().Title.Should().Be("Crash 5");
        }
    }

    #endregion
}