using AutoMapper;
using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories;
using WardrobeManager.Api.Repositories.Interfaces;
using WardrobeManager.Api.Services.Implementation;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.Services;
using WardrobeManager.Shared.StaticResources;

namespace WardrobeManager.Api.Tests.Services;

public class ClothingServiceTests
{
    private const string DefaultUserId = "test-userid";
    private const int DefaultItemId = 1;
    private const string ValidBase64 = "YQ=="; // a

    private Mock<IClothingRepository> _mockRepo;
    private Mock<IMapper> _mockMapper;
    private FakeLogger<ClothingService> _fakeLogger;
    private Mock<IFileService> _mockFileService;
    private Mock<IMiscMethods> _mockMiscMethods;
    private ClothingService _serviceToTest;

    [SetUp]
    public void Setup()
    {
        // Mock the service and its dependencies
        _mockRepo = new Mock<IClothingRepository>();
        _mockMapper = new Mock<IMapper>();
        _fakeLogger = new FakeLogger<ClothingService>();
        _mockFileService = new Mock<IFileService>();
        _mockMiscMethods = new Mock<IMiscMethods>();

        _serviceToTest = new ClothingService(_mockRepo.Object, _mockMapper.Object, _mockFileService.Object,
            _fakeLogger, _mockMiscMethods.Object);
    }

    #region GetClothingItem

    [Test]
    public async Task GetClothingItem_ClothingItemExists_ReturnsClothingItem()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var clothingItemDto = CreateSampleClothingItemDTO();
        _mockRepo
            .Setup(r => r.GetAsync(clothingItem.UserId, clothingItem.Id))
            .ReturnsAsync(clothingItem);
        _mockMapper
            .Setup(m => m.Map<ClothingItemDTO>(clothingItem))
            .Returns(clothingItemDto);

// Act
        var result = await _serviceToTest.GetClothingItemAsync(clothingItem.UserId, clothingItem.Id);

// Assert
        result.Should().BeEquivalentTo(clothingItemDto);
    }

    [Test]
    public async Task GetClothingItem_ClothingItemDoesNotExist_ReturnsNull()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        _mockRepo
            .Setup(r => r.GetAsync(clothingItem.UserId, 1000))
            .ReturnsAsync((ClothingItem?)null);
        // Act
        var result = await _serviceToTest.GetClothingItemAsync(clothingItem.UserId, 1000);
        // Assert
        _mockRepo.Verify(r => r.GetAsync(clothingItem.UserId, 1000), Times.Once);
        result.Should().BeNull();
    }

    #endregion

    #region GetAllClothingAsync

    [Test]
    public async Task GetAllClothingAsync_OneItemExists_ReturnsOneItem()
    {
        // Arrange
        var items = CreateSampleClothingItems(5);
        var itemsDto = CreateSampleClothingItemsDTO(5);

        _mockRepo
            .Setup(r => r.GetAllAsync(DefaultUserId))
            .ReturnsAsync(items);

        _mockMapper
            .Setup(m => m.Map<List<ClothingItemDTO>>(items))
            .Returns(itemsDto);
        // Act
        var result = await _serviceToTest.GetAllClothingAsync(items.First().UserId);
        // Assert
        _mockRepo.Verify(r => r.GetAllAsync(items.First().UserId), Times.Once);
        result.Should().BeEquivalentTo(itemsDto);
    }

    [Test]
    public async Task GetAllClothingAsync_MultipleItemsExists_ReturnsAllItems()
    {
        // Arrange
        var items = CreateSampleClothingItems(5);
        var itemsDto = CreateSampleClothingItemsDTO(5);

        _mockRepo
            .Setup(r => r.GetAllAsync(DefaultUserId))
            .ReturnsAsync(items);

        _mockMapper
            .Setup(m => m.Map<List<ClothingItemDTO>>(items))
            .Returns(itemsDto);
        // Act
        var result = await _serviceToTest.GetAllClothingAsync(DefaultUserId);

        // Assert
        result.Should().BeEquivalentTo(itemsDto);
    }

    [Test]
    public async Task GetAllClothingAsync_NoClothingItemsExist_ReturnsEmptyList()
    {
        // Arrange
        var items = new List<ClothingItem>();
        var itemsDto = new List<ClothingItemDTO>();

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(items);
        _mockMapper.Setup(m => m.Map<List<ClothingItemDTO>>(items)).Returns(itemsDto);

        // Act
        var result = await _serviceToTest.GetAllClothingAsync(DefaultUserId);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeEquivalentTo(itemsDto);
            result.Should().BeEmpty();
        }
    }

    #endregion

    #region AddNewClothingItem

    [Test]
    public async Task AddNewClothingItem_InvalidImageBase64_DoesNotCreateImageFile()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var newClothingItem = CreateSampleNewClothingItem();
        _mockMapper.Setup(m => m.Map<ClothingItem>(newClothingItem)).Returns(clothingItem);
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(newClothingItem.ImageBase64))
            .Returns(false);
        // Act
        await _serviceToTest.AddNewClothingItem(clothingItem.UserId, newClothingItem);
        // Assert
        _mockMapper.Verify(x => x.Map<ClothingItem>(newClothingItem), Times.Once);
        _mockMiscMethods.Verify(x => x.IsValidBase64(newClothingItem.ImageBase64), Times.Once);
        _mockFileService.Verify(
            x => x.SaveImage(It.Is<Guid>(g => g != Guid.Empty), It.IsAny<string>()),
            Times.Never);
        _mockRepo.Verify(x => x.CreateAsync(It.Is<ClothingItem>(ci =>
            ci.UserId == clothingItem.UserId &&
            ci.ImageGuid == null
        )), Times.Once);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
    }

    [Test]
    public async Task AddNewClothingItem_ValidImageBase64_CreatesImageFile()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var newClothingItem = CreateSampleNewClothingItem(ValidBase64);
        _mockMapper.Setup(m => m.Map<ClothingItem>(newClothingItem)).Returns(clothingItem);
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(newClothingItem.ImageBase64))
            .Returns(true);
        // Act
        await _serviceToTest.AddNewClothingItem(clothingItem.UserId, newClothingItem);
        // Assert
        _mockMapper.Verify(x => x.Map<ClothingItem>(newClothingItem), Times.Once);
        _mockMiscMethods.Verify(x => x.IsValidBase64(newClothingItem.ImageBase64), Times.Once);
        _mockFileService.Verify(
            x => x.SaveImage(It.Is<Guid>(g => g != Guid.Empty), It.Is<string>(s => s == ValidBase64)),
            Times.Once);
        _mockRepo.Verify(x => x.CreateAsync(It.Is<ClothingItem>(ci =>
            ci.UserId == clothingItem.UserId &&
            ci.ImageGuid != null
        )), Times.Once);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
    }

    #endregion

    #region EditClothingItem

    [Test]
    public async Task EditClothingItem_ItemExists_UpdatesFieldsAndSaves()
    {
        // Arrange
        var beforeEdit = DateTime.UtcNow.AddHours(-1);
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.DateUpdated = beforeEdit;
        var editedItem = CreateSampleEditedClothingItem();
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(false);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.Name.Should().Be("Edited Name");
            clothingItem.Category.Should().Be(ClothingCategory.Jeans);
            clothingItem.Colour.Should().Be(ClothingColour.Blue);
            clothingItem.Size.Should().Be(ClothingSize.Large);
            clothingItem.Notes.Should().Be("Edited notes");
            clothingItem.DateUpdated.Should().BeAfter(beforeEdit);
        }
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
        _mockFileService.Verify(x => x.SaveImage(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        _mockFileService.Verify(x => x.DeleteImage(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task EditClothingItem_ItemDoesNotExist_ReturnsFalseAndDoesNotSave()
    {
        // Arrange
        var editedItem = CreateSampleEditedClothingItem();
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync((ClothingItem?)null);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeFalse();
            _fakeLogger.Collector.LatestRecord.Should().NotBeNull();
            _fakeLogger.Collector.LatestRecord.Message.Should().Contain("not found");
        }
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
    }

    [Test]
    public async Task EditClothingItem_ValidNewImage_ReplacesImageAndDeletesOldImage()
    {
        // Arrange
        var oldImageGuid = Guid.NewGuid();
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ImageGuid = oldImageGuid;
        var editedItem = CreateSampleEditedClothingItem(ValidBase64);
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(true);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.ImageGuid.Should().NotBeNull();
            clothingItem.ImageGuid.Should().NotBe(oldImageGuid);
        }
        _mockFileService.Verify(
            x => x.SaveImage(It.Is<Guid>(g => g == clothingItem.ImageGuid), ValidBase64),
            Times.Once);
        _mockFileService.Verify(x => x.DeleteImage(oldImageGuid), Times.Once);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
    }

    [Test]
    public async Task EditClothingItem_NoNewImage_KeepsOldImageGuid()
    {
        // Arrange
        var oldImageGuid = Guid.NewGuid();
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ImageGuid = oldImageGuid;
        var editedItem = CreateSampleEditedClothingItem(null);
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(false);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.ImageGuid.Should().Be(oldImageGuid);
        }
        _mockFileService.Verify(x => x.SaveImage(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        _mockFileService.Verify(x => x.DeleteImage(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task EditClothingItem_InvalidNewImageBase64_KeepsOldImageGuid()
    {
        // Arrange
        var oldImageGuid = Guid.NewGuid();
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ImageGuid = oldImageGuid;
        var editedItem = CreateSampleEditedClothingItem("not-valid-base64!!!");
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(false);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.ImageGuid.Should().Be(oldImageGuid);
        }
        _mockFileService.Verify(x => x.SaveImage(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void EditClothingItem_AutoMapperConfig_CopiesEditableFieldsAndIgnoresIdentityAndImage()
    {
        // Arrange - same mapping configuration as Program.cs, built the
        // same way (AddAutoMapper) so the config itself is exercised
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg =>
        {
            cfg.CreateMap<EditedClothingItemDTO, ClothingItem>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.ImageGuid, opt => opt.Ignore());
        });
        var mapper = services.BuildServiceProvider().GetRequiredService<IMapper>();
        var existing = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        var existingImageGuid = Guid.NewGuid();
        existing.ImageGuid = existingImageGuid;
        var edited = CreateSampleEditedClothingItem();

        // Act
        mapper.Map(edited, existing);

        // Assert
        using (new AssertionScope())
        {
            existing.Id.Should().Be(DefaultItemId);
            existing.UserId.Should().Be(DefaultUserId);
            existing.ImageGuid.Should().Be(existingImageGuid);
            existing.Name.Should().Be("Edited Name");
            existing.Category.Should().Be(ClothingCategory.Jeans);
            existing.Colour.Should().Be(ClothingColour.Blue);
            existing.Size.Should().Be(ClothingSize.Large);
            existing.Notes.Should().Be("Edited notes");
        }
    }

    private void SetupEditMapping()
    {
        // Simulate AutoMapper copying the editable fields onto the entity
        _mockMapper
            .Setup(m => m.Map(It.IsAny<EditedClothingItemDTO>(), It.IsAny<ClothingItem>()))
            .Returns((EditedClothingItemDTO src, ClothingItem dest) =>
            {
                dest.Name = src.Name;
                dest.Category = src.Category;
                dest.Colour = src.Colour;
                dest.Size = src.Size;
                dest.Notes = src.Notes;
                return dest;
            });
    }

    private EditedClothingItemDTO CreateSampleEditedClothingItem(string? imageBase64 = null)
    {
        return new EditedClothingItemDTO
        {
            Id = DefaultItemId,
            Name = "Edited Name",
            Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue,
            Size = ClothingSize.Large,
            Notes = "Edited notes",
            ImageBase64 = imageBase64
        };
    }

    #endregion

    #region Seasons

    [Test]
    public async Task AddNewClothingItem_WithTwoSeasons_StoresBothSeasonRows()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var newClothingItem = CreateSampleNewClothingItem();
        newClothingItem.Seasons = new List<Season> { Season.Winter, Season.Spring };
        _mockMapper.Setup(m => m.Map<ClothingItem>(newClothingItem)).Returns(clothingItem);
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(newClothingItem.ImageBase64))
            .Returns(false);

        // Act
        await _serviceToTest.AddNewClothingItem(clothingItem.UserId, newClothingItem);

        // Assert
        _mockRepo.Verify(x => x.CreateAsync(It.Is<ClothingItem>(ci =>
            ci.ItemSeasons.Select(s => s.Season).SequenceEqual(new[] { Season.Winter, Season.Spring })
        )), Times.Once);
    }

    [Test]
    public async Task AddNewClothingItem_WithNoSeasons_StoresNoSeasonRows()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var newClothingItem = CreateSampleNewClothingItem();
        newClothingItem.Seasons = new List<Season>();
        _mockMapper.Setup(m => m.Map<ClothingItem>(newClothingItem)).Returns(clothingItem);
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(newClothingItem.ImageBase64))
            .Returns(false);

        // Act
        await _serviceToTest.AddNewClothingItem(clothingItem.UserId, newClothingItem);

        // Assert
        _mockRepo.Verify(x => x.CreateAsync(It.Is<ClothingItem>(ci =>
            ci.ItemSeasons.Count == 0
        )), Times.Once);
    }

    [Test]
    public async Task AddNewClothingItem_WithDuplicateAndCombinedSeasons_NormalizesRows()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem();
        var newClothingItem = CreateSampleNewClothingItem();
        newClothingItem.Seasons = new List<Season> { Season.Fall, Season.Fall, Season.FallAndWinter };
        _mockMapper.Setup(m => m.Map<ClothingItem>(newClothingItem)).Returns(clothingItem);
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(newClothingItem.ImageBase64))
            .Returns(false);

        // Act
        await _serviceToTest.AddNewClothingItem(clothingItem.UserId, newClothingItem);

        // Assert
        _mockRepo.Verify(x => x.CreateAsync(It.Is<ClothingItem>(ci =>
            ci.ItemSeasons.Select(s => s.Season).SequenceEqual(new[] { Season.Fall, Season.Winter })
        )), Times.Once);
    }

    [Test]
    public async Task EditClothingItem_ReplacesSeasonSet()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ItemSeasons = new List<ItemSeason> { new() { Season = Season.Fall } };
        var editedItem = CreateSampleEditedClothingItem();
        editedItem.Seasons = new List<Season> { Season.Spring, Season.Summer };
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(false);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.ItemSeasons.Select(s => s.Season)
                .Should().Equal(Season.Spring, Season.Summer);
        }
    }

    [Test]
    public async Task EditClothingItem_WithNoSeasons_ClearsSeasonRows()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ItemSeasons = new List<ItemSeason>
        {
            new() { Season = Season.Fall },
            new() { Season = Season.Winter }
        };
        var editedItem = CreateSampleEditedClothingItem();
        editedItem.Seasons = new List<Season>();
        _mockRepo
            .Setup(r => r.GetAsync(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        SetupEditMapping();
        _mockMiscMethods
            .Setup(x => x.IsValidBase64(editedItem.ImageBase64))
            .Returns(false);

        // Act
        var result = await _serviceToTest.EditClothingItem(DefaultUserId, editedItem);

        // Assert
        using (new AssertionScope())
        {
            result.Should().BeTrue();
            clothingItem.ItemSeasons.Should().BeEmpty();
        }
    }

    [Test]
    public void ClothingItemToDTO_AutoMapperConfig_MapsSeasonRowsToList()
    {
        // Arrange - same mapping configuration as Program.cs, built the
        // same way (AddAutoMapper) so the config itself is exercised
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg =>
        {
            cfg.CreateMap<ClothingItem, ClothingItemDTO>()
                .ForMember(dest => dest.Seasons,
                    opt => opt.MapFrom(src => src.ItemSeasons.Select(s => s.Season)));
        });
        var mapper = services.BuildServiceProvider().GetRequiredService<IMapper>();
        var item = CreateSampleClothingItem();
        item.ItemSeasons = new List<ItemSeason>
        {
            new() { Season = Season.Winter },
            new() { Season = Season.Spring }
        };

        // Act
        var dto = mapper.Map<ClothingItemDTO>(item);

        // Assert
        dto.Seasons.Should().Equal(Season.Winter, Season.Spring);
    }

    [Test]
    public void NewDTOToEntity_AutoMapperConfig_IgnoresSeasons()
    {
        // Arrange - same mapping configuration as Program.cs
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg =>
        {
            cfg.CreateMap<NewClothingItemDTO, ClothingItem>()
                .ForMember(dest => dest.ItemSeasons, opt => opt.Ignore());
        });
        var mapper = services.BuildServiceProvider().GetRequiredService<IMapper>();
        var dto = CreateSampleNewClothingItem();
        dto.Seasons = new List<Season> { Season.Fall, Season.Winter };

        // Act
        var entity = mapper.Map<ClothingItem>(dto);

        // Assert - the service fills the rows; the map itself leaves them alone
        entity.ItemSeasons.Should().BeEmpty();
    }

    [Test]
    public void EditDTOToEntity_AutoMapperConfig_KeepsExistingSeasonRows()
    {
        // Arrange - same mapping configuration as Program.cs
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg =>
        {
            cfg.CreateMap<EditedClothingItemDTO, ClothingItem>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.ImageGuid, opt => opt.Ignore())
                .ForMember(dest => dest.ItemSeasons, opt => opt.Ignore());
        });
        var mapper = services.BuildServiceProvider().GetRequiredService<IMapper>();
        var existing = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        existing.ItemSeasons = new List<ItemSeason> { new() { Season = Season.Fall } };
        var edited = CreateSampleEditedClothingItem();
        edited.Seasons = new List<Season> { Season.Spring, Season.Summer };

        // Act
        mapper.Map(edited, existing);

        // Assert - the map leaves the rows alone; the service replaces them
        existing.ItemSeasons.Select(s => s.Season).Should().Equal(Season.Fall);
    }

    #endregion

    #region RemoveClothingItem

    [Test]
    public async Task RemoveClothingItem_ItemDoesNotExist_ErrorLogged()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(clothingItem.UserId, clothingItem.Id))
            .ReturnsAsync(null as ClothingItem);
        // Act
        await _serviceToTest.DeleteClothingItem(clothingItem.UserId, clothingItem.Id);
        // Assert
        var latestLog = _fakeLogger.Collector.LatestRecord;
        latestLog.Should().NotBeNull();
        latestLog.Level.Should().Be(LogLevel.Information);
        latestLog.Message.Should().Contain("not found"); // or whatever your message is
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
    }

    [Test]
    public async Task RemoveClothingItem_ItemExistsAndImageGuidNull_SoftDeletesWithoutTouchingFile()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        await _serviceToTest.DeleteClothingItem(DefaultUserId, DefaultItemId);
        // Assert: row stays, DeletedAt is set, nothing is removed or moved
        _mockRepo.Verify(x => x.Remove(It.IsAny<ClothingItem>()), Times.Never);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
        _mockFileService.Verify(x => x.DeleteImage(It.IsAny<Guid>()), Times.Never);
        clothingItem.DeletedAt.Should().NotBeNull();
        clothingItem.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task RemoveClothingItem_ItemExistsAndImageGuidExists_SoftDeletesWithoutTouchingFile()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ImageGuid = Guid.NewGuid();
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        await _serviceToTest.DeleteClothingItem(DefaultUserId, DefaultItemId);
        // Assert: the image stays in uploads/ so a restore is complete
        _mockRepo.Verify(x => x.Remove(It.IsAny<ClothingItem>()), Times.Never);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
        _mockFileService.Verify(x => x.DeleteImage(It.Is<Guid>(s => s == clothingItem.ImageGuid)), Times.Never);
        clothingItem.DeletedAt.Should().NotBeNull();
    }

    [Test]
    public async Task RemoveClothingItem_AlreadyDeleted_IsNoOp()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        var deletedAt = DateTime.UtcNow.AddDays(-2);
        clothingItem.DeletedAt = deletedAt;
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        await _serviceToTest.DeleteClothingItem(DefaultUserId, DefaultItemId);
        // Assert: the original deletion time is kept, nothing is saved
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
        clothingItem.DeletedAt.Should().Be(deletedAt);
    }

    #endregion

    #region GetDeletedClothingAsync

    [Test]
    public async Task GetDeletedClothingAsync_DeletedItemsExist_ReturnsThem()
    {
        // Arrange
        var deletedItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        deletedItem.DeletedAt = DateTime.UtcNow;
        var items = new List<ClothingItem> { deletedItem };
        var dtos = new List<ClothingItemDTO>
        {
            new() { Id = DefaultItemId, Name = "test", DeletedAt = deletedItem.DeletedAt }
        };
        _mockRepo
            .Setup(r => r.GetDeletedAsync(DefaultUserId))
            .ReturnsAsync(items);
        _mockMapper
            .Setup(m => m.Map<List<ClothingItemDTO>>(items))
            .Returns(dtos);
        // Act
        var result = await _serviceToTest.GetDeletedClothingAsync(DefaultUserId);
        // Assert
        _mockRepo.Verify(r => r.GetDeletedAsync(DefaultUserId), Times.Once);
        result.Should().BeEquivalentTo(dtos);
    }

    #endregion

    #region RestoreClothingItem

    [Test]
    public async Task RestoreClothingItem_DeletedItem_ClearsDeletedAt()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.DeletedAt = DateTime.UtcNow.AddDays(-1);
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        var result = await _serviceToTest.RestoreClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().BeTrue();
        clothingItem.DeletedAt.Should().BeNull();
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
    }

    [Test]
    public async Task RestoreClothingItem_NotDeletedItem_ReturnsFalseWithoutSaving()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        var result = await _serviceToTest.RestoreClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().BeFalse();
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
    }

    [Test]
    public async Task RestoreClothingItem_ItemDoesNotExist_ReturnsFalse()
    {
        // Arrange
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(null as ClothingItem);
        // Act
        var result = await _serviceToTest.RestoreClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().BeFalse();
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
    }

    #endregion

    #region PurgeClothingItem

    [Test]
    public async Task PurgeClothingItem_DeletedItemWithImage_RemovesRowAndMovesImage()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.DeletedAt = DateTime.UtcNow;
        clothingItem.ImageGuid = Guid.NewGuid();
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        var result = await _serviceToTest.PurgeClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().Be(PurgeResult.Purged);
        _mockRepo.Verify(x => x.Remove(clothingItem), Times.Once);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
        _mockFileService.Verify(x => x.DeleteImage(It.Is<Guid>(s => s == clothingItem.ImageGuid)), Times.Once);
    }

    [Test]
    public async Task PurgeClothingItem_DeletedItemWithoutImage_RemovesRow()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.DeletedAt = DateTime.UtcNow;
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        var result = await _serviceToTest.PurgeClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().Be(PurgeResult.Purged);
        _mockRepo.Verify(x => x.Remove(clothingItem), Times.Once);
        _mockFileService.Verify(x => x.DeleteImage(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task PurgeClothingItem_ActiveItem_RefusesWithoutDeleting()
    {
        // Arrange
        var clothingItem = CreateSampleClothingItem(DefaultUserId, DefaultItemId);
        clothingItem.ImageGuid = Guid.NewGuid();
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(clothingItem);
        // Act
        var result = await _serviceToTest.PurgeClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().Be(PurgeResult.NotDeleted);
        _mockRepo.Verify(x => x.Remove(It.IsAny<ClothingItem>()), Times.Never);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
        _mockFileService.Verify(x => x.DeleteImage(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task PurgeClothingItem_ItemDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _mockRepo
            .Setup(r => r.GetAsyncIncludingDeleted(DefaultUserId, DefaultItemId))
            .ReturnsAsync(null as ClothingItem);
        // Act
        var result = await _serviceToTest.PurgeClothingItem(DefaultUserId, DefaultItemId);
        // Assert
        result.Should().Be(PurgeResult.NotFound);
        _mockRepo.Verify(x => x.Remove(It.IsAny<ClothingItem>()), Times.Never);
        _mockRepo.Verify(x => x.SaveAsync(), Times.Never);
    }

    #endregion

    #region Private methods

    private ClothingItem CreateSampleClothingItem(Guid? imageGuid = null)
    {
        var clothingItem = new ClothingItem
        {
            Name = "test",
            Category = ClothingCategory.None,
            Colour = ClothingColour.Red,
            Notes = "test notes",
            Season = Season.None,
            Size = ClothingSize.NotSpecified,
            WearLocation = WearLocation.None,
            ImageGuid = imageGuid,
            UserId = DefaultUserId,
            Id = DefaultItemId
        };
        return clothingItem;
    }

    private ClothingItem CreateSampleClothingItem(string userId, int itemId)
    {
        var item = CreateSampleClothingItem();
        item.UserId = userId;
        item.Id = itemId;
        return item;
    }

    private List<ClothingItem> CreateSampleClothingItems(int amount, string userId = DefaultUserId)
    {
        List<ClothingItem> items = [];
        var currentItemId = DefaultItemId;
        for (int i = 0; i < amount; i++)
        {
            items.Add(CreateSampleClothingItem(userId, currentItemId++));
        }

        return items;
    }

    private ClothingItemDTO CreateSampleClothingItemDTO(Guid? imageGuid = null)
    {
        var clothingItem = new ClothingItemDTO
        {
            Name = "test",
            Category = ClothingCategory.None,
            Colour = ClothingColour.Red,
            Notes = "test notes",
            Size = ClothingSize.NotSpecified,
            ImageGuid = imageGuid,
            Id = DefaultItemId
        };
        return clothingItem;
    }

    private ClothingItemDTO CreateSampleClothingItemDTO(int itemId)
    {
        var item = CreateSampleClothingItemDTO();
        item.Id = itemId;
        return item;
    }

    private List<ClothingItemDTO> CreateSampleClothingItemsDTO(int amount, string userId = DefaultUserId)
    {
        List<ClothingItemDTO> items = [];
        var currentItemId = DefaultItemId;
        for (int i = 0; i < amount; i++)
        {
            items.Add(CreateSampleClothingItemDTO(currentItemId++));
        }

        return items;
    }


    private NewClothingItemDTO CreateSampleNewClothingItem(string? imageBase64 = null)
    {
        var item = new NewClothingItemDTO
        {
            Name = "test",
            Category = ClothingCategory.None,
            ImageBase64 = imageBase64,
            Size = ClothingSize.NotSpecified
        };
        return item;
    }

    private List<NewClothingItemDTO> CreateSampleNewClothingItems(int amount)
    {
        List<NewClothingItemDTO> items = [];
        for (int i = 0; i < amount; i++)
        {
            items.Add(CreateSampleNewClothingItem());
        }

        return items;
    }

    #endregion
}