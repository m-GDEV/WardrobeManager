using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Moq;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Presentation.ViewModels;
using WardrobeManager.Presentation.Tests.Helpers;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Services;
using ActionType = WardrobeManager.Presentation.ViewModels.Pages.ActionType;
using Blazing.Mvvm.Components;
using WardrobeManager.Presentation.ViewModels.Pages;

namespace WardrobeManager.Presentation.Tests.ViewModels;

public class WardrobeViewModelTests
{
    private Mock<IApiService> _mockApiService;
    private Mock<INotificationService> _mockNotificationService;
    private Mock<IMiscMethods> _mockMiscMethods;
    private Mock<IConfiguration> _mockConfiguration;
    private WardrobeViewModel _viewModel;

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

        _viewModel = new WardrobeViewModel(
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

    #region FetchItemAndUpdate / OnInitializedAsync

    [Test]
    public async Task OnInitializedAsync_WhenCalled_FetchesAndSetsClothingItems()
    {
        // Arrange
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = 1, Name = "T-Shirt" },
            new ClothingItemDTO { Id = 2, Name = "Jeans" }
        };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);

        // Act
        await _viewModel.OnInitializedAsync();

        // Assert
        using (new AssertionScope())
        {
            _viewModel.ClothingItems.Should().HaveCount(2);
            _viewModel.ActionDialogStates.Should().HaveCount(2);
            _viewModel.ActionDialogStates.Keys.Should().Contain(1);
            _viewModel.ActionDialogStates.Keys.Should().Contain(2);
        }
    }

    [Test]
    public async Task FetchItemAndUpdate_WhenCalled_PreservesOpenDialogStatesForSurvivingItems()
    {
        // Arrange - first fetch sets up states
        var items = new List<ClothingItemDTO> { new ClothingItemDTO { Id = 1, Name = "T-Shirt" } };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();

        // Manually open both dialogs for the item
        _viewModel.ActionDialogStates[1].ShowDelete = true;
        _viewModel.ActionDialogStates[1].ShowEdit = true;

        // Act - second fetch must not close the open dialogs
        await _viewModel.FetchItemAndUpdate();

        // Assert - states were preserved
        using (new AssertionScope())
        {
            _viewModel.ActionDialogStates[1].ShowDelete.Should().BeTrue();
            _viewModel.ActionDialogStates[1].ShowEdit.Should().BeTrue();
        }
    }

    [Test]
    public async Task FetchItemAndUpdate_WhenCalled_DropsDialogStatesForRemovedItems()
    {
        // Arrange - first fetch sets up states for two items
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO { Id = 1, Name = "T-Shirt" },
            new ClothingItemDTO { Id = 2, Name = "Jeans" }
        };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();
        _viewModel.ActionDialogStates[2].ShowDelete = true;

        // Act - second fetch returns only item 1 (item 2 was removed)
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync())
            .ReturnsAsync(new List<ClothingItemDTO> { new ClothingItemDTO { Id = 1, Name = "T-Shirt" } });
        await _viewModel.FetchItemAndUpdate();

        // Assert - removed item's state is gone, surviving item keeps a state entry
        using (new AssertionScope())
        {
            _viewModel.ActionDialogStates.Should().HaveCount(1);
            _viewModel.ActionDialogStates.Keys.Should().Contain(1);
        }
    }

    [Test]
    public async Task BeginEdit_WhenViewModelReinitialises_EditDialogStaysOpen()
    {
        // Regression test: the edit dialog's content component
        // (NewOrEditItemSection) shares this ViewModel, so opening the
        // dialog initialises it, which re-runs OnInitializedAsync, which
        // calls FetchItemAndUpdate. That used to reset the dialog states
        // and close the edit dialog the moment it opened.
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);

        // Act - simulate the edit dialog's content component initialising
        await _viewModel.OnInitializedAsync();

        // Assert - the dialog is still open and the draft is intact
        using (new AssertionScope())
        {
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeTrue();
            _viewModel.EditedItem.Name.Should().Be("T-Shirt");
            _viewModel.EditedItem.Notes.Should().Be("Original notes");
        }
    }

    #endregion

    #region RemoveItem

    [Test]
    public async Task RemoveItem_WhenCalled_DeletesItemAndRefreshes()
    {
        // Arrange
        var itemId = 42;
        var items = new List<ClothingItemDTO> { new ClothingItemDTO { Id = 99, Name = "Remaining" } };
        _mockApiService.Setup(s => s.DeleteClothingItemAsync(itemId)).Returns(Task.CompletedTask);
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);

        // Act
        await _viewModel.RemoveItem(itemId);

        // Assert
        _mockApiService.Verify(s => s.DeleteClothingItemAsync(itemId), Times.Once);
        _mockApiService.Verify(s => s.GetAllClothingItemsAsync(), Times.Once);
        _viewModel.ClothingItems.Should().HaveCount(1);
    }

    #endregion

    #region UpdateActionDialogState

    [Test]
    public async Task UpdateActionDialogState_Delete_SetsShowDeleteFlag()
    {
        // Arrange
        var items = new List<ClothingItemDTO> { new ClothingItemDTO { Id = 1, Name = "T-Shirt" } };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();

        // Act
        _viewModel.UpdateActionDialogState(1, ActionType.Delete, true);

        // Assert
        _viewModel.ActionDialogStates[1].ShowDelete.Should().BeTrue();
    }

    [Test]
    public async Task UpdateActionDialogState_Edit_SetsShowEditFlag()
    {
        // Arrange
        var items = new List<ClothingItemDTO> { new ClothingItemDTO { Id = 1, Name = "T-Shirt" } };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();

        // Act
        _viewModel.UpdateActionDialogState(1, ActionType.Edit, true);

        // Assert
        _viewModel.ActionDialogStates[1].ShowEdit.Should().BeTrue();
    }

    [Test]
    public void UpdateActionDialogState_WhenItemDoesNotExist_NotifiesError()
    {
        // Arrange - ActionDialogStates is empty

        // Act
        _viewModel.UpdateActionDialogState(999, ActionType.Delete, true);

        // Assert
        _mockNotificationService.Verify(
            s => s.AddNotification(It.IsAny<string>(), WardrobeManager.Shared.Enums.NotificationType.Error),
            Times.Once);
    }

    #endregion

    #region BeginEdit / SubmitEditAsync / CancelEdit

    private async Task SetupWardrobeWithOneItem()
    {
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium, Notes = "Original notes"
            }
        };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();
    }

    [Test]
    public async Task BeginEdit_WhenCalled_CopiesItemValuesIntoDraftAndOpensDialog()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        var item = _viewModel.ClothingItems![0];

        // Act
        _viewModel.BeginEdit(item);

        // Assert
        using (new AssertionScope())
        {
            _viewModel.EditedItem.Id.Should().Be(1);
            _viewModel.EditedItem.Name.Should().Be("T-Shirt");
            _viewModel.EditedItem.Category.Should().Be(ClothingCategory.TShirt);
            _viewModel.EditedItem.Colour.Should().Be(ClothingColour.Red);
            _viewModel.EditedItem.Size.Should().Be(ClothingSize.Medium);
            _viewModel.EditedItem.Notes.Should().Be("Original notes");
            _viewModel.EditingImages.Should().BeEmpty();
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeTrue();
        }
    }

    [Test]
    public async Task BeginEdit_WhenItemHasImages_CopiesImagesIntoGallery()
    {
        // Arrange
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = new List<ClothingItemImageDTO>
                {
                    new() { ImageGuid = first, IsPrimary = true, SortOrder = 0 },
                    new() { ImageGuid = second, IsPrimary = false, SortOrder = 1 },
                },
            },
        };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();

        // Act
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);

        // Assert
        using (new AssertionScope())
        {
            _viewModel.EditingImages.Should().HaveCount(2);
            _viewModel.EditingImages[0].ImageGuid.Should().Be(first);
            _viewModel.EditingImages[0].IsPrimary.Should().BeTrue();
            _viewModel.EditingImages[1].ImageGuid.Should().Be(second);
        }
    }

    [Test]
    public async Task SubmitEditAsync_WhenDraftIsValid_CallsApiNotifiesSuccessAndRefreshes()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.EditedItem.Name = "Edited T-Shirt";
        _viewModel.EditedItem.Colour = ClothingColour.Blue;
        _viewModel.EditedItem.Notes = "Edited notes";
        _mockApiService.Setup(s => s.EditClothingItemAsync(It.IsAny<EditedClothingItemDTO>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _viewModel.SubmitEditAsync();

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            _mockApiService.Verify(s => s.EditClothingItemAsync(It.Is<EditedClothingItemDTO>(d =>
                d.Id == 1 && d.Name == "Edited T-Shirt" && d.Colour == ClothingColour.Blue &&
                d.Notes == "Edited notes")), Times.Once);
            _mockNotificationService.Verify(
                s => s.AddNotification(It.Is<string>(m => m.Contains("Edited T-Shirt")),
                    WardrobeManager.Shared.Enums.NotificationType.Success),
                Times.Once);
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeFalse();
            _mockApiService.Verify(s => s.GetAllClothingItemsAsync(), Times.AtLeastOnce);
        }
    }

    [Test]
    public async Task SubmitEditAsync_WhenDraftNameIsEmpty_DoesNotCallApiAndKeepsDialogOpen()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.EditedItem.Name = "";

        // Act
        var result = await _viewModel.SubmitEditAsync();

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeFalse();
            _mockApiService.Verify(s => s.EditClothingItemAsync(It.IsAny<EditedClothingItemDTO>()), Times.Never);
            _mockNotificationService.Verify(
                s => s.AddNotification(It.IsAny<string>(), WardrobeManager.Shared.Enums.NotificationType.Error),
                Times.Once);
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeTrue();
        }
    }

    [Test]
    public async Task SubmitEditAsync_WhenDraftNotesTooLong_DoesNotCallApi()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.EditedItem.Notes = new string('a', 501);

        // Act
        var result = await _viewModel.SubmitEditAsync();

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeFalse();
            _mockApiService.Verify(s => s.EditClothingItemAsync(It.IsAny<EditedClothingItemDTO>()), Times.Never);
        }
    }

    [Test]
    public async Task SubmitEditAsync_WhenApiThrows_NotifiesErrorAndKeepsDialogOpen()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _mockApiService.Setup(s => s.EditClothingItemAsync(It.IsAny<EditedClothingItemDTO>()))
            .ThrowsAsync(new HttpRequestException("Cannot reach backend"));

        // Act
        var result = await _viewModel.SubmitEditAsync();

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeFalse();
            _mockNotificationService.Verify(
                s => s.AddNotification(It.IsAny<string>(), WardrobeManager.Shared.Enums.NotificationType.Error),
                Times.Once);
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeTrue();
        }
    }

    [Test]
    public async Task CancelEdit_WhenCalled_ClosesDialogWithoutCallingApiAndDiscardsDraft()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.EditedItem.Name = "Changed but not saved";

        // Act
        _viewModel.CancelEdit(1);

        // Assert
        using (new AssertionScope())
        {
            _viewModel.GetActionStateSafely(1, ActionType.Edit).Should().BeFalse();
            _viewModel.EditedItem.Name.Should().Be(string.Empty);
            _mockApiService.Verify(s => s.EditClothingItemAsync(It.IsAny<EditedClothingItemDTO>()), Times.Never);
        }
    }

    #endregion

    #region GetActionStateSafely

    [Test]
    public async Task GetActionStateSafely_WhenDeleteIsSet_ReturnsTrue()
    {
        // Arrange
        var items = new List<ClothingItemDTO> { new ClothingItemDTO { Id = 1, Name = "T-Shirt" } };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();
        _viewModel.UpdateActionDialogState(1, ActionType.Delete, true);

        // Act
        var result = _viewModel.GetActionStateSafely(1, ActionType.Delete);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public void GetActionStateSafely_WhenItemDoesNotExist_ReturnsFalse()
    {
        // Arrange - no items loaded

        // Act
        var result = _viewModel.GetActionStateSafely(999, ActionType.Delete);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region SetPrimaryImageAsync

    [Test]
    public async Task SetPrimaryImageAsync_CallsApiAndRefreshesGallery()
    {
        // Arrange
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var before = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = new List<ClothingItemImageDTO>
                {
                    new() { ImageGuid = first, IsPrimary = true, SortOrder = 0 },
                    new() { ImageGuid = second, IsPrimary = false, SortOrder = 1 },
                },
            },
        };
        var after = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = new List<ClothingItemImageDTO>
                {
                    new() { ImageGuid = first, IsPrimary = false, SortOrder = 0 },
                    new() { ImageGuid = second, IsPrimary = true, SortOrder = 1 },
                },
            },
        };
        _mockApiService.SetupSequence(s => s.GetAllClothingItemsAsync())
            .ReturnsAsync(before)
            .ReturnsAsync(after);
        await _viewModel.FetchItemAndUpdate();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);

        // Act
        await _viewModel.SetPrimaryImageAsync(second);

        // Assert
        _mockApiService.Verify(s => s.SetPrimaryImageAsync(1, second), Times.Once);
        using (new AssertionScope())
        {
            _viewModel.EditingImages[0].IsPrimary.Should().BeFalse();
            _viewModel.EditingImages[1].IsPrimary.Should().BeTrue();
        }
    }

    #endregion

    #region DeleteImage

    [Test]
    public async Task RequestDeleteImage_OpensConfirmationForThatImage()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        var guid = Guid.NewGuid();

        // Act
        _viewModel.RequestDeleteImage(guid);

        // Assert
        using (new AssertionScope())
        {
            _viewModel.PendingDeleteImageGuid.Should().Be(guid);
            _viewModel.ShowDeleteImageDialog.Should().BeTrue();
        }
    }

    [Test]
    public async Task CancelDeleteImage_ClosesConfirmationWithoutCallingApi()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.RequestDeleteImage(Guid.NewGuid());

        // Act
        _viewModel.CancelDeleteImage();

        // Assert
        using (new AssertionScope())
        {
            _viewModel.PendingDeleteImageGuid.Should().BeNull();
            _viewModel.ShowDeleteImageDialog.Should().BeFalse();
        }
        _mockApiService.Verify(s => s.DeleteImageAsync(It.IsAny<int>(), It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task ConfirmDeleteImageAsync_CallsApiClosesDialogAndRefreshesGallery()
    {
        // Arrange
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var before = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = new List<ClothingItemImageDTO>
                {
                    new() { ImageGuid = first, IsPrimary = true, SortOrder = 0 },
                    new() { ImageGuid = second, IsPrimary = false, SortOrder = 1 },
                },
            },
        };
        var after = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = new List<ClothingItemImageDTO>
                {
                    new() { ImageGuid = second, IsPrimary = true, SortOrder = 0 },
                },
            },
        };
        _mockApiService.SetupSequence(s => s.GetAllClothingItemsAsync())
            .ReturnsAsync(before)
            .ReturnsAsync(after);
        await _viewModel.FetchItemAndUpdate();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        _viewModel.RequestDeleteImage(first);

        // Act
        await _viewModel.ConfirmDeleteImageAsync();

        // Assert
        _mockApiService.Verify(s => s.DeleteImageAsync(1, first), Times.Once);
        using (new AssertionScope())
        {
            _viewModel.ShowDeleteImageDialog.Should().BeFalse();
            _viewModel.PendingDeleteImageGuid.Should().BeNull();
            _viewModel.EditingImages.Should().HaveCount(1);
            _viewModel.EditingImages[0].ImageGuid.Should().Be(second);
            _viewModel.EditingImages[0].IsPrimary.Should().BeTrue();
        }
    }

    [Test]
    public async Task ConfirmDeleteImageAsync_WhenNothingPending_DoesNotCallApi()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);

        // Act
        await _viewModel.ConfirmDeleteImageAsync();

        // Assert
        _mockApiService.Verify(s => s.DeleteImageAsync(It.IsAny<int>(), It.IsAny<Guid>()), Times.Never);
    }

    #endregion

    #region UploadAdditionalImages

    [Test]
    public async Task UploadAdditionalImages_TwoFiles_CallsApiWithBothAndRefreshes()
    {
        // Arrange
        await SetupWardrobeWithOneItem();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        var files = new List<IBrowserFile>
        {
            MockBrowserFile(new byte[] { 1, 2, 3, 4 }),
            MockBrowserFile(new byte[] { 5, 6 }),
        };

        // Act
        await _viewModel.UploadAdditionalImages(new InputFileChangeEventArgs(files));

        // Assert
        _mockApiService.Verify(s => s.AddImagesToItemAsync(1,
            It.Is<List<string>>(l => l.Count == 2 && l[0] == "AQIDBA==" && l[1] == "BQY=")), Times.Once);
    }

    [Test]
    public async Task UploadAdditionalImages_WhenAlreadyAtFiveImages_DoesNotCallApi()
    {
        // Arrange
        var guids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var items = new List<ClothingItemDTO>
        {
            new ClothingItemDTO
            {
                Id = 1, Name = "T-Shirt", Category = ClothingCategory.TShirt,
                Colour = ClothingColour.Red, Size = ClothingSize.Medium,
                Images = guids.Select((g, i) => new ClothingItemImageDTO
                    { ImageGuid = g, IsPrimary = i == 0, SortOrder = i }).ToList(),
            },
        };
        _mockApiService.Setup(s => s.GetAllClothingItemsAsync()).ReturnsAsync(items);
        await _viewModel.FetchItemAndUpdate();
        _viewModel.BeginEdit(_viewModel.ClothingItems![0]);
        var files = new List<IBrowserFile> { MockBrowserFile(new byte[] { 1 }) };

        // Act
        await _viewModel.UploadAdditionalImages(new InputFileChangeEventArgs(files));

        // Assert
        _mockApiService.Verify(s => s.AddImagesToItemAsync(It.IsAny<int>(), It.IsAny<List<string>>()), Times.Never);
        _mockNotificationService.Verify(
            n => n.AddNotification(It.IsAny<string>(), NotificationType.Warning), Times.Once);
    }

    #endregion

    private static IBrowserFile MockBrowserFile(byte[] content)
    {
        var file = new Mock<IBrowserFile>();
        file.SetupGet(f => f.Size).Returns(content.Length);
        file.Setup(f => f.OpenReadStream(It.IsAny<long>())).Returns(new MemoryStream(content));
        return file.Object;
    }

    #region Seasons

    [Test]
    public void ToggleSeason_WhenNotSelected_AddsSeasonToEditedItem()
    {
        // Act
        _viewModel.ToggleSeason(Season.Spring);

        // Assert
        _viewModel.EditedItem.Seasons.Should().Equal(Season.Spring);
    }

    [Test]
    public void ToggleSeason_WhenSelected_RemovesSeasonFromEditedItem()
    {
        // Arrange
        _viewModel.EditedItem.Seasons = new List<Season> { Season.Spring, Season.Summer };

        // Act
        _viewModel.ToggleSeason(Season.Spring);

        // Assert
        _viewModel.EditedItem.Seasons.Should().Equal(Season.Summer);
    }

    [Test]
    public void BeginEdit_CopiesSeasonsIntoDraftWithoutSharingTheList()
    {
        // Arrange
        var item = new ClothingItemDTO
        {
            Id = 1,
            Name = "Jacket",
            Seasons = new List<Season> { Season.Fall, Season.Winter }
        };

        // Act
        _viewModel.BeginEdit(item);
        _viewModel.ToggleSeason(Season.Fall);

        // Assert - the draft changed, the listed item did not
        using (new AssertionScope())
        {
            _viewModel.EditedItem.Seasons.Should().Equal(Season.Winter);
            item.Seasons.Should().Equal(Season.Fall, Season.Winter);
        }
    }

    [Test]
    public void FilteredClothingItems_WithSeasonFilter_ReturnsOnlyTaggedItems()
    {
        // Arrange
        _viewModel.ClothingItems = new List<ClothingItemDTO>
        {
            new() { Id = 1, Name = "Jacket", Seasons = new List<Season> { Season.Fall, Season.Winter } },
            new() { Id = 2, Name = "Tee", Seasons = new List<Season> { Season.Spring } },
            new() { Id = 3, Name = "Scarf", Seasons = new List<Season>() },
        };

        // Act + Assert - a multi-tagged item shows up under each of its seasons
        using (new AssertionScope())
        {
            _viewModel.SeasonFilter = Season.Winter;
            _viewModel.FilteredClothingItems.Select(i => i.Id).Should().Equal(1);

            _viewModel.SeasonFilter = Season.Fall;
            _viewModel.FilteredClothingItems.Select(i => i.Id).Should().Equal(1);

            _viewModel.SeasonFilter = Season.Spring;
            _viewModel.FilteredClothingItems.Select(i => i.Id).Should().Equal(2);

            _viewModel.SeasonFilter = Season.None;
            _viewModel.FilteredClothingItems.Select(i => i.Id).Should().Equal(1, 2, 3);
        }
    }

    [Test]
    public void GetSeasonFilterDisplay_None_ReturnsAllSeasons()
    {
        _viewModel.GetSeasonFilterDisplay(Season.None).Should().Be("All seasons");
    }

    [Test]
    public void SeasonFilterOptions_ListsAllSeasonsPlusNone()
    {
        _viewModel.SeasonFilterOptions.Should().Equal(
            Season.None, Season.Fall, Season.Winter, Season.Spring, Season.Summer);
    }

    [Test]
    public void GetSeasonFilterDisplay_Season_ReturnsNameWithEmoji()
    {
        // Arrange
        _mockMiscMethods.Setup(m => m.GetNameWithSpacesFromEnum(Season.Fall)).Returns("🍂 Fall");

        // Act + Assert
        _viewModel.GetSeasonFilterDisplay(Season.Fall).Should().Be("🍂 Fall");
    }

    #endregion

    #region ExportWardrobeAsync

    [Test]
    public async Task ExportWardrobeAsync_JsonNoFilter_ReturnsZipDownloadAndPassesNullSeason()
    {
        // Arrange
        var bytes = new byte[] { 1, 2, 3 };
        _mockApiService
            .Setup(s => s.GetWardrobeExportAsync("json", null))
            .ReturnsAsync(bytes);

        // Act
        var result = await _viewModel.ExportWardrobeAsync("json");

        // Assert
        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result!.Content.Should().Equal(bytes);
            result.ContentType.Should().Be("application/zip");
            result.FileName.Should().Match($"wardrobe-export-{DateTime.UtcNow:yyyy-MM-dd}.zip");
            _viewModel.IsExporting.Should().BeFalse();
        }
        _mockApiService.Verify(s => s.GetWardrobeExportAsync("json", null), Times.Once);
    }

    [Test]
    public async Task ExportWardrobeAsync_CsvWithSeasonFilter_PassesSeasonAndReturnsCsvDownload()
    {
        // Arrange
        var bytes = new byte[] { 4, 5 };
        _viewModel.SeasonFilter = Season.Fall;
        _mockApiService
            .Setup(s => s.GetWardrobeExportAsync("csv", Season.Fall))
            .ReturnsAsync(bytes);

        // Act
        var result = await _viewModel.ExportWardrobeAsync("csv");

        // Assert
        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result!.Content.Should().Equal(bytes);
            result.ContentType.Should().Be("text/csv");
            result.FileName.Should().Match($"wardrobe-export-{DateTime.UtcNow:yyyy-MM-dd}.csv");
            _viewModel.IsExporting.Should().BeFalse();
        }
        _mockApiService.Verify(s => s.GetWardrobeExportAsync("csv", Season.Fall), Times.Once);
    }

    [Test]
    public async Task ExportWardrobeAsync_ApiThrows_NotifiesErrorReturnsNullAndClearsBusyFlag()
    {
        // Arrange
        _mockApiService
            .Setup(s => s.GetWardrobeExportAsync(It.IsAny<string>(), It.IsAny<Season?>()))
            .ThrowsAsync(new HttpRequestException("boom"));

        // Act
        var result = await _viewModel.ExportWardrobeAsync("json");

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeNull();
            _viewModel.IsExporting.Should().BeFalse();
        }
        _mockNotificationService.Verify(
            s => s.AddNotification(It.IsAny<string>(), NotificationType.Error),
            Times.Once);
    }

    #endregion
}
