using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Presentation.ViewModels;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.StaticResources;
using Blazing.Mvvm.Components;
using Microsoft.Extensions.Configuration;
using WardrobeManager.Presentation.ViewModels.Pages;
using WardrobeManager.Shared.Services;

namespace WardrobeManager.Presentation.Tests.ViewModels;

public class AddClothingItemViewModelTests
{
    private Mock<IApiService> _mockApiService;
    private Mock<INotificationService> _mockNotificationService;
    private Mock<IMiscMethods> _mockMiscMethods;
    private Mock<IConfiguration> _mockConfiguration;
    private AddClothingItemViewModel _viewModel;

    [SetUp]
    public void Setup()
    {
        _mockApiService = new Mock<IApiService>();
        _mockNotificationService = new Mock<INotificationService>();
        _mockMiscMethods = new Mock<IMiscMethods>();
        _mockConfiguration = new Mock<IConfiguration>();

        _mockMiscMethods
            .Setup(m => m.ConvertEnumToCollection<ClothingCategory>())
            .Returns(new List<ClothingCategory> { ClothingCategory.TShirt, ClothingCategory.Jeans });
        _mockMiscMethods
            .Setup(m => m.ConvertEnumToCollection<ClothingColour>())
            .Returns(new List<ClothingColour> { ClothingColour.Red, ClothingColour.Blue });
        _mockMiscMethods
            .Setup(m => m.ConvertEnumToCollection<ClothingSize>())
            .Returns(new List<ClothingSize> { ClothingSize.Small, ClothingSize.Medium });

        _viewModel = new AddClothingItemViewModel(
            _mockApiService.Object,
            _mockNotificationService.Object,
            _mockMiscMethods.Object,
            _mockConfiguration.Object
        );
    }

    [TearDown]
    public void TearDown()
    {
        _viewModel.Dispose();
    }

    #region SubmitAsync

    [Test]
    public async Task SubmitAsync_WhenItemIsValid_CallsApiAndNotifiesSuccess()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO { Name = "My Jeans", Category = ClothingCategory.Jeans };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>())).Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        using (new AssertionScope())
        {
            _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()), Times.Once);
            _mockNotificationService.Verify(
                s => s.AddNotification(It.Is<string>(m => m.Contains("My Jeans")), NotificationType.Success),
                Times.Once);
        }
    }

    [Test]
    public async Task SubmitAsync_WhenItemIsValid_ResetsNewClothingItem()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO { Name = "My Jeans", Category = ClothingCategory.Jeans };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>())).Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert - NewClothingItem should be reset to default
        _viewModel.NewClothingItem.Name.Should().Be(string.Empty);
    }

    [Test]
    public async Task SubmitAsync_WhenItemNameIsEmpty_DoesNotCallApi()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO { Name = "", Category = ClothingCategory.Jeans };

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        using (new AssertionScope())
        {
            _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()), Times.Never);
            _mockNotificationService.Verify(
                s => s.AddNotification(It.IsAny<string>(), NotificationType.Error),
                Times.Once);
        }
    }

    #endregion

    #region GetNameWithSpacesAndEmoji

    [Test]
    public void GetNameWithSpacesAndEmoji_WhenCalled_DelegatesToMiscMethods()
    {
        // Arrange
        _mockMiscMethods
            .Setup(m => m.GetNameWithSpacesFromEnum(ClothingCategory.TShirt))
            .Returns("👕 T Shirt");

        // Act
        var result = _viewModel.GetNameWithSpacesAndEmoji(ClothingCategory.TShirt);

        // Assert
        result.Should().Be("👕 T Shirt");
    }

    #endregion

    #region ClothingCategories / ClothingSizes

    [Test]
    public void ClothingCategories_WhenInstantiated_IsPopulated()
    {
        _viewModel.ClothingCategories.Should().NotBeNullOrEmpty();
    }

    [Test]
    public void ClothingSizes_WhenInstantiated_IsPopulated()
    {
        _viewModel.ClothingSizes.Should().NotBeNullOrEmpty();
    }

    [Test]
    public void ClothingColours_WhenInstantiated_IsPopulated()
    {
        _viewModel.ClothingColours.Should().NotBeNullOrEmpty();
    }

    [Test]
    public async Task SubmitAsync_WhenItemHasColourAndNotes_PassesThemToApi()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans", Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue, Notes = "Bought on sale", Size = ClothingSize.Medium
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>())).Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Colour == ClothingColour.Blue && d.Notes == "Bought on sale")), Times.Once);
    }

    #endregion

    #region RetakePhoto

    [Test]
    public void RetakePhoto_WhenImageIsSet_ClearsImageAndKeepsOtherFields()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans", Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue, Notes = "Bought on sale",
            Size = ClothingSize.Medium, ImageBase64 = "iVBORw0KGgoAAAANSUhEUg=="
        };

        // Act
        _viewModel.RetakePhoto();

        // Assert - only the image is cleared
        using (new AssertionScope())
        {
            _viewModel.NewClothingItem.ImageBase64.Should().BeNull();
            _viewModel.NewClothingItem.Name.Should().Be("My Jeans");
            _viewModel.NewClothingItem.Category.Should().Be(ClothingCategory.Jeans);
            _viewModel.NewClothingItem.Colour.Should().Be(ClothingColour.Blue);
            _viewModel.NewClothingItem.Notes.Should().Be("Bought on sale");
            _viewModel.NewClothingItem.Size.Should().Be(ClothingSize.Medium);
        }
    }

    [Test]
    public void RetakePhoto_WhenNoImageSet_LeavesOtherFieldsUnchanged()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans", Category = ClothingCategory.Jeans, ImageBase64 = null
        };

        // Act
        _viewModel.RetakePhoto();

        // Assert - no-op, nothing else touched
        using (new AssertionScope())
        {
            _viewModel.NewClothingItem.ImageBase64.Should().BeNull();
            _viewModel.NewClothingItem.Name.Should().Be("My Jeans");
            _viewModel.NewClothingItem.Category.Should().Be(ClothingCategory.Jeans);
        }
    }

    [Test]
    public async Task SubmitAsync_AfterRetake_PostsItemWithoutImage()
    {
        // Arrange - capture a photo, retake it, then save: the saved item
        // must carry no image, and the other fields must survive the retake
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans", Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue, ImageBase64 = "iVBORw0KGgoAAAANSUhEUg=="
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);
        _viewModel.RetakePhoto();

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Name == "My Jeans" && d.Colour == ClothingColour.Blue &&
            d.ImageBase64 == null)), Times.Once);
    }

    #endregion

    #region Seasons

    [Test]
    public void Seasons_OnlyListsBaseSeasons()
    {
        _viewModel.Seasons.Should().Equal(
            Season.Fall, Season.Winter, Season.Spring, Season.Summer);
    }

    [Test]
    public void ToggleSeason_WhenNotSelected_AddsSeason()
    {
        // Act
        _viewModel.ToggleSeason(Season.Fall);

        // Assert
        _viewModel.NewClothingItem.Seasons.Should().Equal(Season.Fall);
    }

    [Test]
    public void ToggleSeason_WhenSelected_RemovesSeason()
    {
        // Arrange
        _viewModel.NewClothingItem.Seasons = new List<Season> { Season.Fall, Season.Winter };

        // Act
        _viewModel.ToggleSeason(Season.Fall);

        // Assert
        _viewModel.NewClothingItem.Seasons.Should().Equal(Season.Winter);
    }

    [Test]
    public async Task SubmitAsync_WithSeasons_SendsSeasonsToApi()
    {
        // Arrange
        _viewModel.NewClothingItem.Name = "My Jeans";
        _viewModel.ToggleSeason(Season.Fall);
        _viewModel.ToggleSeason(Season.Winter);
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Seasons.SequenceEqual(new[] { Season.Fall, Season.Winter }))), Times.Once);
    }

    #endregion
}
