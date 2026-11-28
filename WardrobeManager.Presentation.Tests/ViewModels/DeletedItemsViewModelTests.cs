using FluentAssertions;
using Moq;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Presentation.ViewModels.Pages;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Presentation.Tests.ViewModels;

public class DeletedItemsViewModelTests
{
    private Mock<IApiService> _mockApiService;
    private Mock<INotificationService> _mockNotificationService;
    private DeletedItemsViewModel _viewModel;

    [SetUp]
    public void Setup()
    {
        _mockApiService = new Mock<IApiService>();
        _mockNotificationService = new Mock<INotificationService>();

        _viewModel = new DeletedItemsViewModel(
            _mockApiService.Object,
            _mockNotificationService.Object
        );
    }

    [TearDown]
    public void TearDown()
    {
        _viewModel.Dispose();
    }

    #region OnInitializedAsync / FetchDeletedItems

    [Test]
    public async Task OnInitializedAsync_WhenCalled_FetchesAndSetsDeletedItems()
    {
        // Arrange
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = 1, Name = "T-Shirt", DeletedAt = DateTime.UtcNow },
            new ClothingItemDTO { Id = 2, Name = "Jeans", DeletedAt = DateTime.UtcNow }
        };
        _mockApiService.Setup(s => s.GetDeletedClothingItemsAsync()).ReturnsAsync(items);

        // Act
        await _viewModel.OnInitializedAsync();

        // Assert
        _viewModel.DeletedItems.Should().BeEquivalentTo(items);
    }

    #endregion

    #region RestoreItem

    [Test]
    public async Task RestoreItem_WhenCalled_RestoresAndRefetches()
    {
        // Arrange
        var itemId = 1;
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = itemId, Name = "T-Shirt", DeletedAt = DateTime.UtcNow }
        };
        _mockApiService.Setup(s => s.GetDeletedClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.OnInitializedAsync();

        // Act
        await _viewModel.RestoreItem(itemId);

        // Assert
        _mockApiService.Verify(s => s.RestoreClothingItemAsync(itemId), Times.Once);
        _mockApiService.Verify(s => s.GetDeletedClothingItemsAsync(), Times.Exactly(2));
        _mockNotificationService.Verify(s => s.AddNotification(
            It.Is<string>(m => m.Contains("Restored")), NotificationType.Success), Times.Once);
    }

    [Test]
    public async Task RestoreItem_WhenApiThrows_ShowsErrorAndDoesNotRefetch()
    {
        // Arrange
        var itemId = 1;
        _mockApiService.Setup(s => s.RestoreClothingItemAsync(itemId))
            .ThrowsAsync(new HttpRequestException("boom"));

        // Act
        await _viewModel.RestoreItem(itemId);

        // Assert
        _mockNotificationService.Verify(s => s.AddNotification(
            It.Is<string>(m => m.Contains("Could not restore")), NotificationType.Error), Times.Once);
        _mockApiService.Verify(s => s.GetDeletedClothingItemsAsync(), Times.Never);
    }

    #endregion

    #region Purge confirmation

    [Test]
    public void RequestPurge_WhenCalled_SetsItemPendingPurge()
    {
        // Act
        _viewModel.RequestPurge(7);

        // Assert
        _viewModel.ItemPendingPurge.Should().Be(7);
    }

    [Test]
    public void CancelPurge_WhenCalled_ClearsItemPendingPurge()
    {
        // Arrange
        _viewModel.RequestPurge(7);

        // Act
        _viewModel.CancelPurge();

        // Assert
        _viewModel.ItemPendingPurge.Should().BeNull();
    }

    [Test]
    public async Task ConfirmPurge_WhenCalled_PurgesClearsPendingAndRefetches()
    {
        // Arrange
        var itemId = 1;
        _mockApiService.Setup(s => s.GetDeletedClothingItemsAsync())
            .ReturnsAsync(new List<ClothingItemDTO>());
        _viewModel.RequestPurge(itemId);

        // Act
        await _viewModel.ConfirmPurge(itemId);

        // Assert
        _mockApiService.Verify(s => s.PurgeClothingItemAsync(itemId), Times.Once);
        _viewModel.ItemPendingPurge.Should().BeNull();
        _mockApiService.Verify(s => s.GetDeletedClothingItemsAsync(), Times.Once);
        _mockNotificationService.Verify(s => s.AddNotification(
            It.Is<string>(m => m.Contains("permanently deleted")), NotificationType.Success), Times.Once);
    }

    [Test]
    public async Task ConfirmPurge_WhenApiThrows_ShowsErrorAndKeepsDialogOpen()
    {
        // Arrange
        var itemId = 1;
        _mockApiService.Setup(s => s.PurgeClothingItemAsync(itemId))
            .ThrowsAsync(new HttpRequestException("boom"));
        _viewModel.RequestPurge(itemId);

        // Act
        await _viewModel.ConfirmPurge(itemId);

        // Assert
        _mockNotificationService.Verify(s => s.AddNotification(
            It.Is<string>(m => m.Contains("Could not delete")), NotificationType.Error), Times.Once);
        _viewModel.ItemPendingPurge.Should().Be(itemId);
        _mockApiService.Verify(s => s.GetDeletedClothingItemsAsync(), Times.Never);
    }

    #endregion
}
