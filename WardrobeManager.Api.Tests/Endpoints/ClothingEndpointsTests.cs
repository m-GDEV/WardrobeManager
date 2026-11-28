using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Endpoints;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Endpoints;

public class ClothingEndpointsTests
{
    private Mock<IClothingService> _mockClothingService;

    [SetUp]
    public void Setup()
    {
        _mockClothingService = new Mock<IClothingService>();
    }

    #region GetClothing

    [Test]
    public async Task GetClothing_WhenUserHasClothingItems_ReturnsOkWithItems()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var clothingItemDtos = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt }
        };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.GetAllClothingAsync(user.Id))
            .ReturnsAsync(clothingItemDtos);

        // Act
        var result = await ClothingEndpoints.GetClothingAsync(httpContext, _mockClothingService.Object);

        // Assert
        var okResult = result as Ok<List<ClothingItemDTO>?>;
        using (new AssertionScope())
        {
            okResult.Should().NotBeNull();
            okResult!.Value.Should().HaveCount(1);
        }
    }

    [Test]
    public async Task GetClothing_WhenUserHasNoClothingItems_ReturnsOkWithEmptyList()
    {
        // Arrange
        var user = new User { Id = "empty-user-id" };
        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.GetAllClothingAsync(user.Id))
            .ReturnsAsync(new List<ClothingItemDTO>());

        // Act
        var result = await ClothingEndpoints.GetClothingAsync(httpContext, _mockClothingService.Object);

        // Assert
        var okResult = result as Ok<List<ClothingItemDTO>?>;
        using (new AssertionScope())
        {
            okResult.Should().NotBeNull();
            okResult!.Value.Should().BeEmpty();
        }
    }

    #endregion

    #region AddNewClothingItem

    [Test]
    public async Task AddNewClothingItem_WhenItemIsValid_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var newItem = new NewClothingItemDTO { Name = "Jeans", Category = ClothingCategory.Jeans };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.AddNewClothingItem(user.Id, newItem))
            .Returns(Task.CompletedTask);

        // Act
        var result = await ClothingEndpoints.AddNewClothingItemAsync(newItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task AddNewClothingItem_WhenItemNameIsEmpty_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var newItem = new NewClothingItemDTO { Name = "", Category = ClothingCategory.Jeans };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        // Act
        var result = await ClothingEndpoints.AddNewClothingItemAsync(newItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
    }

    #endregion

    #region EditClothingItem

    [Test]
    public async Task EditClothingItem_WhenItemIsValid_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var editedItem = new EditedClothingItemDTO { Id = 1, Name = "Jeans", Category = ClothingCategory.Jeans };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.EditClothingItem(user.Id, editedItem))
            .ReturnsAsync(true);

        // Act
        var result = await ClothingEndpoints.EditClothingItemAsync(editedItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        _mockClothingService.Verify(s => s.EditClothingItem(user.Id, editedItem), Times.Once);
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task EditClothingItem_WhenItemNameIsEmpty_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var editedItem = new EditedClothingItemDTO { Id = 1, Name = "", Category = ClothingCategory.Jeans };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        // Act
        var result = await ClothingEndpoints.EditClothingItemAsync(editedItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        _mockClothingService.Verify(s => s.EditClothingItem(It.IsAny<string>(), It.IsAny<EditedClothingItemDTO>()), Times.Never);
        result.Should().BeOfType<BadRequest<string>>();
    }

    [Test]
    public async Task EditClothingItem_WhenNotesTooLong_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var editedItem = new EditedClothingItemDTO { Id = 1, Name = "Jeans", Notes = new string('a', 501) };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        // Act
        var result = await ClothingEndpoints.EditClothingItemAsync(editedItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
    }

    [Test]
    public async Task EditClothingItem_WhenItemDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var editedItem = new EditedClothingItemDTO { Id = 42, Name = "Jeans", Category = ClothingCategory.Jeans };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.EditClothingItem(user.Id, editedItem))
            .ReturnsAsync(false);

        // Act
        var result = await ClothingEndpoints.EditClothingItemAsync(editedItem, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<NotFound<string>>();
    }

    #endregion

    #region DeleteClothingItem

    [Test]
    public async Task DeleteClothingItem_WhenCalled_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.DeleteClothingItem(user.Id, itemId))
            .Returns(Task.CompletedTask);

        // Act
        var result = await ClothingEndpoints.DeleteClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        _mockClothingService.Verify(s => s.DeleteClothingItem(user.Id, itemId), Times.Once);
        result.Should().BeOfType<Ok>();
    }

    #endregion

    #region GetDeletedClothing

    [Test]
    public async Task GetDeletedClothing_WhenCalled_ReturnsOkWithDeletedItems()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var deletedDtos = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = 1, Name = "T-Shirt", DeletedAt = DateTime.UtcNow }
        };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.GetDeletedClothingAsync(user.Id))
            .ReturnsAsync(deletedDtos);

        // Act
        var result = await ClothingEndpoints.GetDeletedClothingAsync(httpContext, _mockClothingService.Object);

        // Assert
        var okResult = result as Ok<List<ClothingItemDTO>?>;
        using (new AssertionScope())
        {
            okResult.Should().NotBeNull();
            okResult!.Value.Should().HaveCount(1);
        }
    }

    #endregion

    #region RestoreClothingItem

    [Test]
    public async Task RestoreClothingItem_WhenCalled_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.RestoreClothingItem(user.Id, itemId))
            .ReturnsAsync(true);

        // Act
        var result = await ClothingEndpoints.RestoreClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        _mockClothingService.Verify(s => s.RestoreClothingItem(user.Id, itemId), Times.Once);
        result.Should().BeOfType<Ok>();
    }

    #endregion

    #region PurgeClothingItem

    [Test]
    public async Task PurgeClothingItem_WhenPurged_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.PurgeClothingItem(user.Id, itemId))
            .ReturnsAsync(PurgeResult.Purged);

        // Act
        var result = await ClothingEndpoints.PurgeClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task PurgeClothingItem_WhenItemDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.PurgeClothingItem(user.Id, itemId))
            .ReturnsAsync(PurgeResult.NotFound);

        // Act
        var result = await ClothingEndpoints.PurgeClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<NotFound<string>>();
    }

    [Test]
    public async Task PurgeClothingItem_WhenItemIsNotDeleted_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.PurgeClothingItem(user.Id, itemId))
            .ReturnsAsync(PurgeResult.NotDeleted);

        // Act
        var result = await ClothingEndpoints.PurgeClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
    }

    [Test]
    public async Task PurgeClothingItem_WhenServiceReturnsUnknownResult_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var itemId = 42;

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.PurgeClothingItem(user.Id, itemId))
            .ReturnsAsync((PurgeResult)99);

        // Act
        var result = await ClothingEndpoints.PurgeClothingItemAsync(itemId, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
    }

    #endregion

    #region AddImagesToItem

    [Test]
    public async Task AddImagesToItem_WhenAdded_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new AddImagesDTO { ItemId = 42, ImageBase64s = new List<string> { "YQ==" } };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.AddImagesToItem(user.Id, dto.ItemId, dto.ImageBase64s))
            .ReturnsAsync(AddImagesResult.Added);

        // Act
        var result = await ClothingEndpoints.AddImagesToItemAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task AddImagesToItem_WhenItemDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new AddImagesDTO { ItemId = 42, ImageBase64s = new List<string> { "YQ==" } };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.AddImagesToItem(user.Id, dto.ItemId, dto.ImageBase64s))
            .ReturnsAsync(AddImagesResult.NotFound);

        // Act
        var result = await ClothingEndpoints.AddImagesToItemAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<NotFound<string>>();
    }

    [Test]
    public async Task AddImagesToItem_WhenTooMany_ReturnsBadRequest()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new AddImagesDTO { ItemId = 42, ImageBase64s = new List<string> { "YQ==" } };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.AddImagesToItem(user.Id, dto.ItemId, dto.ImageBase64s))
            .ReturnsAsync(AddImagesResult.TooMany);

        // Act
        var result = await ClothingEndpoints.AddImagesToItemAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
    }

    [Test]
    public async Task AddImagesToItem_WhenMoreThanFiveImages_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange: the validator rejects the request before the service runs
        var user = new User { Id = "test-user-id" };
        var dto = new AddImagesDTO
        {
            ItemId = 42,
            ImageBase64s = new List<string> { "YQ==", "Yg==", "Yw==", "ZA==", "ZQ==", "Zg==" },
        };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        // Act
        var result = await ClothingEndpoints.AddImagesToItemAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
        _mockClothingService.Verify(
            s => s.AddImagesToItem(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<List<string>>()),
            Times.Never);
    }

    #endregion

    #region SetPrimaryImage

    [Test]
    public async Task SetPrimaryImage_WhenUpdated_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new SetPrimaryImageDTO { ItemId = 42, ImageGuid = Guid.NewGuid() };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.SetPrimaryImage(user.Id, dto.ItemId, dto.ImageGuid))
            .ReturnsAsync(true);

        // Act
        var result = await ClothingEndpoints.SetPrimaryImageAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task SetPrimaryImage_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new SetPrimaryImageDTO { ItemId = 42, ImageGuid = Guid.NewGuid() };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.SetPrimaryImage(user.Id, dto.ItemId, dto.ImageGuid))
            .ReturnsAsync(false);

        // Act
        var result = await ClothingEndpoints.SetPrimaryImageAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<NotFound<string>>();
    }

    #endregion

    #region DeleteImage

    [Test]
    public async Task DeleteImage_WhenDeleted_ReturnsOk()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new DeleteImageDTO { ItemId = 42, ImageGuid = Guid.NewGuid() };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.DeleteImage(user.Id, dto.ItemId, dto.ImageGuid))
            .ReturnsAsync(true);

        // Act
        var result = await ClothingEndpoints.DeleteImageAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<Ok>();
    }

    [Test]
    public async Task DeleteImage_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        var user = new User { Id = "test-user-id" };
        var dto = new DeleteImageDTO { ItemId = 42, ImageGuid = Guid.NewGuid() };

        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = user;

        _mockClothingService
            .Setup(s => s.DeleteImage(user.Id, dto.ItemId, dto.ImageGuid))
            .ReturnsAsync(false);

        // Act
        var result = await ClothingEndpoints.DeleteImageAsync(dto, httpContext, _mockClothingService.Object, null!);

        // Assert
        result.Should().BeOfType<NotFound<string>>();
    }

    #endregion
}
