using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Presentation.ViewModels;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.StaticResources;
using Blazing.Mvvm.Components;
using Microsoft.AspNetCore.Components.Forms;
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
            Size = ClothingSize.Medium, ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };

        // Act
        _viewModel.RetakePhoto();

        // Assert - only the image is cleared
        using (new AssertionScope())
        {
            _viewModel.NewClothingItem.ImageBase64s.Should().BeEmpty();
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
            Name = "My Jeans", Category = ClothingCategory.Jeans
        };

        // Act
        _viewModel.RetakePhoto();

        // Assert - no-op, nothing else touched
        using (new AssertionScope())
        {
            _viewModel.NewClothingItem.ImageBase64s.Should().BeEmpty();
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
            Colour = ClothingColour.Blue, ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);
        _viewModel.RetakePhoto();

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Name == "My Jeans" && d.Colour == ClothingColour.Blue &&
            d.ImageBase64s.Count == 0)), Times.Once);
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

    #region UploadImage

    [Test]
    public async Task UploadImage_TwoFiles_AddsBothInOrderFirstIsPrimary()
    {
        // Arrange
        var files = new List<IBrowserFile>
        {
            MockBrowserFile(new byte[] { 1, 2, 3, 4 }),
            MockBrowserFile(new byte[] { 5, 6 }),
        };

        // Act
        await _viewModel.UploadImage(new InputFileChangeEventArgs(files));

        // Assert
        _viewModel.NewClothingItem.ImageBase64s.Should().Equal("AQIDBA==", "BQY=");
    }

    [Test]
    public async Task UploadImage_WhenAlreadyAtFourImages_OnlyOneMoreIsAdded()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b", "c", "d" };
        var files = new List<IBrowserFile>
        {
            MockBrowserFile(new byte[] { 1 }),
            MockBrowserFile(new byte[] { 2 }),
        };

        // Act
        await _viewModel.UploadImage(new InputFileChangeEventArgs(files));

        // Assert
        using (new AssertionScope())
        {
            _viewModel.NewClothingItem.ImageBase64s.Should().HaveCount(5);
            _mockNotificationService.Verify(
                n => n.AddNotification(It.IsAny<string>(), NotificationType.Warning), Times.Once);
        }
    }

    [Test]
    public async Task UploadImage_WhenAlreadyAtFiveImages_AddsNothing()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b", "c", "d", "e" };
        var files = new List<IBrowserFile> { MockBrowserFile(new byte[] { 1 }) };

        // Act
        await _viewModel.UploadImage(new InputFileChangeEventArgs(files));

        // Assert
        _viewModel.NewClothingItem.ImageBase64s.Should().HaveCount(5);
    }

    #endregion

    #region RemoveImage / MakePrimaryImage

    [Test]
    public void RemoveImage_RemovesOnlyThatImage()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b", "c" };

        // Act
        _viewModel.RemoveImage("b");

        // Assert
        _viewModel.NewClothingItem.ImageBase64s.Should().Equal("a", "c");
    }

    [Test]
    public void MakePrimaryImage_MovesImageToFront()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b", "c" };

        // Act
        _viewModel.MakePrimaryImage("c");

        // Assert
        _viewModel.NewClothingItem.ImageBase64s.Should().Equal("c", "a", "b");
    }

    [Test]
    public void MakePrimaryImage_WhenImageIsAlreadyPrimary_LeavesOrderUnchanged()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b", "c" };

        // Act
        _viewModel.MakePrimaryImage("a");

        // Assert
        _viewModel.NewClothingItem.ImageBase64s.Should().Equal("a", "b", "c");
    }

    #endregion

    #region Quick add step (HasPhotos)

    [Test]
    public void HasPhotos_WhenNoImages_ReturnsFalse()
    {
        _viewModel.HasPhotos.Should().BeFalse();
    }

    [Test]
    public async Task HasPhotos_AfterUpload_ReturnsTrue()
    {
        // Arrange
        var files = new List<IBrowserFile> { MockBrowserFile(new byte[] { 1, 2, 3, 4 }) };

        // Act
        await _viewModel.UploadImage(new InputFileChangeEventArgs(files));

        // Assert - photo present means the details step
        _viewModel.HasPhotos.Should().BeTrue();
    }

    [Test]
    public void HasPhotos_AfterRetake_ReturnsFalse()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a", "b" };

        // Act
        _viewModel.RetakePhoto();

        // Assert - no photo means back to the photo step
        _viewModel.HasPhotos.Should().BeFalse();
    }

    [Test]
    public void HasPhotos_AfterRemovingLastImage_ReturnsFalse()
    {
        // Arrange
        _viewModel.NewClothingItem.ImageBase64s = new List<string> { "a" };

        // Act
        _viewModel.RemoveImage("a");

        // Assert
        _viewModel.HasPhotos.Should().BeFalse();
    }

    [Test]
    public async Task SubmitAsync_WithNameAndPhotoOnly_SavesWithDefaultsForEverythingElse()
    {
        // Arrange - the quick-add minimum: a name and a photo
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans",
            ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Name == "My Jeans" &&
            d.Category == ClothingCategory.None &&
            d.Colour == ClothingColour.None &&
            d.Size == ClothingSize.NotSpecified &&
            d.Seasons.Count == 0 &&
            d.Notes == null &&
            d.ImageBase64s.Count == 1)), Times.Once);
    }

    [Test]
    public async Task SubmitAsync_WithPhotoButEmptyName_DoesNotCallApi()
    {
        // Arrange - photo picked but no name typed yet: stay on the page
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "",
            ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };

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

    [Test]
    public async Task SubmitAsync_WithPhotoAndMoreDetails_SavesEverything()
    {
        // Arrange - details filled in under More details still save through
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans",
            Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue,
            Size = ClothingSize.Medium,
            Notes = "Bought on sale",
            Seasons = new List<Season> { Season.Fall },
            ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert
        _mockApiService.Verify(s => s.AddNewClothingItemAsync(It.Is<NewClothingItemDTO>(d =>
            d.Name == "My Jeans" &&
            d.Category == ClothingCategory.Jeans &&
            d.Colour == ClothingColour.Blue &&
            d.Size == ClothingSize.Medium &&
            d.Notes == "Bought on sale" &&
            d.Seasons.SequenceEqual(new[] { Season.Fall }) &&
            d.ImageBase64s.Count == 1)), Times.Once);
    }

    [Test]
    public async Task SubmitAsync_AfterSuccessfulSave_ReturnsToPhotoStep()
    {
        // Arrange
        _viewModel.NewClothingItem = new NewClothingItemDTO
        {
            Name = "My Jeans",
            ImageBase64s = new List<string> { "iVBORw0KGgoAAAANSUhEUg==" }
        };
        _mockApiService.Setup(s => s.AddNewClothingItemAsync(It.IsAny<NewClothingItemDTO>()))
            .Returns(Task.CompletedTask);

        // Act
        await _viewModel.SubmitAsync();

        // Assert - the form resets, so the next add starts at the photo step again
        _viewModel.HasPhotos.Should().BeFalse();
    }

    #endregion

    private static IBrowserFile MockBrowserFile(byte[] content)
    {
        var file = new Mock<IBrowserFile>();
        file.SetupGet(f => f.Size).Returns(content.Length);
        file.Setup(f => f.OpenReadStream(It.IsAny<long>())).Returns(new MemoryStream(content));
        return file.Object;
    }
}
