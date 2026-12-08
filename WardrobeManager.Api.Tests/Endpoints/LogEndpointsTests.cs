using AutoMapper;
using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Endpoints;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Endpoints;

public class LogEndpointsTests
{
    private Mock<ILoggingService> _mockLoggingService;
    private Mock<IMapper> _mockMapper;

    [SetUp]
    public void Setup()
    {
        _mockLoggingService = new Mock<ILoggingService>();
        _mockMapper = new Mock<IMapper>();
    }

    [Test]
    public async Task GetExceptionLogsAsync_ReturnsOkWithMappedLogs()
    {
        // Arrange
        var logs = new List<Log>
        {
            new("Crash", "boom", LogType.UncaughtException, LogOrigin.Backend)
        };
        var dtos = new List<LogDTO>
        {
            new() { Id = 1, Title = "Crash", Description = "boom", Type = LogType.UncaughtException, Origin = LogOrigin.Backend }
        };
        _mockLoggingService.Setup(s => s.GetRecentExceptionsAsync()).ReturnsAsync(logs);
        _mockMapper.Setup(m => m.Map<List<LogDTO>>(logs)).Returns(dtos);

        // Act
        var result = await LogEndpoints.GetExceptionLogsAsync(_mockLoggingService.Object, _mockMapper.Object);

        // Assert
        var okResult = result as Ok<List<LogDTO>>;
        using (new AssertionScope())
        {
            okResult.Should().NotBeNull();
            okResult!.Value.Should().BeEquivalentTo(dtos);
        }
        _mockLoggingService.Verify(s => s.GetRecentExceptionsAsync(), Times.Once);
    }
}
