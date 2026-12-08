using FluentAssertions;
using Moq;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Presentation.ViewModels.Pages;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Presentation.Tests.ViewModels;

public class DiagnosticsViewModelTests
{
    private Mock<IApiService> _mockApiService;
    private Mock<INotificationService> _mockNotificationService;
    private DiagnosticsViewModel _viewModel;

    [SetUp]
    public void Setup()
    {
        _mockApiService = new Mock<IApiService>();
        _mockNotificationService = new Mock<INotificationService>();

        _viewModel = new DiagnosticsViewModel(
            _mockApiService.Object,
            _mockNotificationService.Object
        );
    }

    [TearDown]
    public void TearDown()
    {
        _viewModel.Dispose();
    }

    #region OnInitializedAsync / FetchExceptionLogs

    [Test]
    public async Task OnInitializedAsync_WhenCalled_FetchesAndSetsExceptionLogs()
    {
        // Arrange
        var logs = new List<LogDTO>
        {
            new() { Id = 1, Title = "Crash", Description = "boom", Type = LogType.UncaughtException, Origin = LogOrigin.Backend, Created = DateTime.UtcNow }
        };
        _mockApiService.Setup(s => s.GetExceptionLogsAsync()).ReturnsAsync(logs);

        // Act
        await _viewModel.OnInitializedAsync();

        // Assert
        _viewModel.ExceptionLogs.Should().BeEquivalentTo(logs);
    }

    #endregion

    #region BuildCopyText

    [Test]
    public void BuildCopyText_WhenLogsExist_FormatsEachEntryNewestFirst()
    {
        // Arrange
        var created = new DateTime(2026, 12, 7, 19, 0, 0, DateTimeKind.Utc);
        _viewModel.ExceptionLogs = new List<LogDTO>
        {
            new() { Id = 2, Title = "New crash", Description = "new boom", Type = LogType.UncaughtException, Origin = LogOrigin.Frontend, Created = created },
            new() { Id = 1, Title = "Old crash", Description = "old boom", Type = LogType.UncaughtException, Origin = LogOrigin.Backend, Created = created.AddHours(-1) }
        };

        // Act
        var text = _viewModel.BuildCopyText();

        // Assert
        text.Should().Be(
            "[2026-12-07 19:00:00 UTC] UncaughtException (Frontend)\nNew crash\nnew boom\n\n" +
            "[2026-12-07 18:00:00 UTC] UncaughtException (Backend)\nOld crash\nold boom");
    }

    [Test]
    public void BuildCopyText_WhenNoLogs_ReturnsEmptyMessage()
    {
        // Arrange
        _viewModel.ExceptionLogs = new List<LogDTO>();

        // Act
        var text = _viewModel.BuildCopyText();

        // Assert
        text.Should().Be("No error logs.");
    }

    #endregion
}
