using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories.Interfaces;
using WardrobeManager.Api.Services.Implementation;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Services;

public class WardrobeExportServiceTests
{
    private const string DefaultUserId = "test-userid";
    private static readonly byte[] JpegBytes = { 0xFF, 0xD8, 0xFF, 0xE0, 0x01, 0x02 };
    private static readonly byte[] PngBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A };
    private static readonly byte[] UnknownBytes = { 0x00, 0x01, 0x02, 0x03 };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private Mock<IClothingRepository> _mockRepo;
    private Mock<IFileService> _mockFileService;
    private WardrobeExportService _serviceToTest;

    [SetUp]
    public void Setup()
    {
        _mockRepo = new Mock<IClothingRepository>();
        _mockFileService = new Mock<IFileService>();
        _serviceToTest = new WardrobeExportService(_mockRepo.Object, _mockFileService.Object);
    }

    #region JSON export

    [Test]
    public async Task JsonExport_ItemWithEverything_ManifestHasAllFieldsAndImagesAreInZip()
    {
        // Arrange
        var primaryGuid = Guid.NewGuid();
        var secondGuid = Guid.NewGuid();
        var item = MakeItem(1, "Winter Jacket");
        item.Category = ClothingCategory.Sweater;
        item.Colour = ClothingColour.Blue;
        item.Size = ClothingSize.Large;
        item.Notes = "Warm, with pockets";
        item.ItemSeasons = new List<ItemSeason>
        {
            new() { Season = Season.Winter },
            new() { Season = Season.Fall }
        };
        item.WearLocation = WearLocation.Outside;
        item.Favourited = true;
        item.DesiredTimesWornBeforeWash = 3;
        item.TimesWornSinceWash = 1;
        item.TimesWornTotal = 5;
        item.LastWorn = new DateTime(2026, 11, 20, 10, 30, 0, DateTimeKind.Utc);
        item.DateAdded = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);
        item.DateUpdated = new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc);
        item.Images = new List<ClothingItemImage>
        {
            new() { ImageGuid = primaryGuid, IsPrimary = true, SortOrder = 0 },
            new() { ImageGuid = secondGuid, IsPrimary = false, SortOrder = 1 }
        };

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem> { item });
        _mockFileService.Setup(f => f.ImageExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _mockFileService.Setup(f => f.GetImage(primaryGuid.ToString())).ReturnsAsync(JpegBytes);
        _mockFileService.Setup(f => f.GetImage(secondGuid.ToString())).ReturnsAsync(PngBytes);

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);

        // Assert
        using var archive = new ZipArchive(new MemoryStream(file.Content));
        archive.Entries.Select(e => e.FullName).Should().BeEquivalentTo(
            "wardrobe.json",
            $"images/{primaryGuid}.jpg",
            $"images/{secondGuid}.png");

        var manifest = await ReadManifestAsync(archive);
        using (new AssertionScope())
        {
            file.ContentType.Should().Be("application/zip");
            file.FileName.Should().Match($"wardrobe-export-{DateTime.UtcNow:yyyy-MM-dd}.zip");
            manifest.FormatVersion.Should().Be("1");
            manifest.Outfits.Should().BeEmpty();
            manifest.Items.Should().HaveCount(1);
        }

        var exported = manifest.Items.Single();
        using (new AssertionScope())
        {
            exported.Id.Should().Be(1);
            exported.Name.Should().Be("Winter Jacket");
            exported.Category.Should().Be(ClothingCategory.Sweater);
            exported.Colour.Should().Be(ClothingColour.Blue);
            exported.Size.Should().Be(ClothingSize.Large);
            exported.Notes.Should().Be("Warm, with pockets");
            exported.Seasons.Should().Equal(Season.Fall, Season.Winter);
            exported.WearLocation.Should().Be(WearLocation.Outside);
            exported.Favourited.Should().BeTrue();
            exported.DesiredTimesWornBeforeWash.Should().Be(3);
            exported.TimesWornSinceWash.Should().Be(1);
            exported.TimesWornTotal.Should().Be(5);
            exported.LastWorn.Should().Be(new DateTime(2026, 11, 20, 10, 30, 0, DateTimeKind.Utc));
            exported.DateAdded.Should().Be(new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc));
            exported.DateUpdated.Should().Be(new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc));
            exported.Images.Should().HaveCount(2);
            exported.Images[0].ImageGuid.Should().Be(primaryGuid);
            exported.Images[0].IsPrimary.Should().BeTrue();
            exported.Images[0].SortOrder.Should().Be(0);
            exported.Images[0].FileName.Should().Be($"images/{primaryGuid}.jpg");
            exported.Images[1].ImageGuid.Should().Be(secondGuid);
            exported.Images[1].IsPrimary.Should().BeFalse();
            exported.Images[1].SortOrder.Should().Be(1);
            exported.Images[1].FileName.Should().Be($"images/{secondGuid}.png");
        }

        (await ReadEntryAsync(archive, $"images/{primaryGuid}.jpg")).Should().Equal(JpegBytes);
        (await ReadEntryAsync(archive, $"images/{secondGuid}.png")).Should().Equal(PngBytes);
    }

    [Test]
    public async Task JsonExport_ItemNeverWorn_LastWornIsNull()
    {
        // Arrange
        var item = MakeItem(1, "Unworn Shirt");
        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem> { item });

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);

        // Assert
        var manifest = await ReadManifestAsync(new ZipArchive(new MemoryStream(file.Content)));
        manifest.Items.Single().LastWorn.Should().BeNull();
    }

    [Test]
    public async Task JsonExport_ImageFileMissing_RowKeptWithoutFileNameAndNoZipEntry()
    {
        // Arrange
        var missingGuid = Guid.NewGuid();
        var item = MakeItem(1, "Orphaned Photo");
        item.Images = new List<ClothingItemImage>
        {
            new() { ImageGuid = missingGuid, IsPrimary = true, SortOrder = 0 }
        };

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem> { item });
        _mockFileService.Setup(f => f.ImageExists(missingGuid)).ReturnsAsync(false);

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);

        // Assert
        using var archive = new ZipArchive(new MemoryStream(file.Content));
        archive.Entries.Select(e => e.FullName).Should().BeEquivalentTo("wardrobe.json");
        var manifest = await ReadManifestAsync(archive);
        var image = manifest.Items.Single().Images.Single();
        image.ImageGuid.Should().Be(missingGuid);
        image.FileName.Should().BeNull();
        _mockFileService.Verify(f => f.GetImage(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task JsonExport_UnknownImageBytes_EntryHasNoExtension()
    {
        // Arrange
        var guid = Guid.NewGuid();
        var item = MakeItem(1, "Mystery File");
        item.Images = new List<ClothingItemImage>
        {
            new() { ImageGuid = guid, IsPrimary = true, SortOrder = 0 }
        };

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem> { item });
        _mockFileService.Setup(f => f.ImageExists(guid)).ReturnsAsync(true);
        _mockFileService.Setup(f => f.GetImage(guid.ToString())).ReturnsAsync(UnknownBytes);

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);

        // Assert
        using var archive = new ZipArchive(new MemoryStream(file.Content));
        archive.Entries.Select(e => e.FullName).Should().BeEquivalentTo(
            "wardrobe.json", $"images/{guid}");
    }

    [Test]
    public async Task JsonExport_EmptyWardrobe_ValidZipWithNoItems()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem>());

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);

        // Assert
        using var archive = new ZipArchive(new MemoryStream(file.Content));
        archive.Entries.Select(e => e.FullName).Should().BeEquivalentTo("wardrobe.json");
        var manifest = await ReadManifestAsync(archive);
        manifest.Items.Should().BeEmpty();
        manifest.Outfits.Should().BeEmpty();
    }

    #endregion

    #region Season filter

    [Test]
    public async Task BuildExportAsync_SeasonFilter_ReturnsOnlyItemsTaggedWithThatSeason()
    {
        // Arrange
        var multiSeason = MakeItem(1, "Transitional Jacket");
        multiSeason.ItemSeasons = new List<ItemSeason>
        {
            new() { Season = Season.Fall },
            new() { Season = Season.Winter }
        };
        var summerOnly = MakeItem(2, "Summer Shorts");
        summerOnly.ItemSeasons = new List<ItemSeason> { new() { Season = Season.Summer } };
        var untagged = MakeItem(3, "Untagged Scarf");

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(
            new List<ClothingItem> { multiSeason, summerOnly, untagged });

        // Act
        var fallFile = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, Season.Fall);
        var winterFile = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, Season.Winter);
        var summerFile = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, Season.Summer);
        var springFile = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, Season.Spring);

        // Assert
        (await ReadManifestAsync(new ZipArchive(new MemoryStream(fallFile.Content))))
            .Items.Select(i => i.Name).Should().BeEquivalentTo("Transitional Jacket");
        (await ReadManifestAsync(new ZipArchive(new MemoryStream(winterFile.Content))))
            .Items.Select(i => i.Name).Should().BeEquivalentTo("Transitional Jacket");
        (await ReadManifestAsync(new ZipArchive(new MemoryStream(summerFile.Content))))
            .Items.Select(i => i.Name).Should().BeEquivalentTo("Summer Shorts");
        (await ReadManifestAsync(new ZipArchive(new MemoryStream(springFile.Content))))
            .Items.Should().BeEmpty();
    }

    [Test]
    public async Task BuildExportAsync_CsvWithSeasonFilter_ReturnsOnlyMatchingRows()
    {
        // Arrange
        var fallItem = MakeItem(1, "Fall Coat");
        fallItem.ItemSeasons = new List<ItemSeason> { new() { Season = Season.Fall } };
        var summerItem = MakeItem(2, "Summer Top");
        summerItem.ItemSeasons = new List<ItemSeason> { new() { Season = Season.Summer } };

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(
            new List<ClothingItem> { fallItem, summerItem });

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Csv, Season.Fall);

        // Assert
        var csv = Encoding.UTF8.GetString(file.Content);
        csv.Should().Contain("Fall Coat");
        csv.Should().NotContain("Summer Top");
    }

    #endregion

    #region CSV export

    [Test]
    public async Task CsvExport_Items_OneRowPerItemWithRightColumnsAndEscaping()
    {
        // Arrange
        var primaryGuid = Guid.NewGuid();
        var secondGuid = Guid.NewGuid();
        var item = MakeItem(1, "Tricky, \"Quoted\" Shirt");
        item.Category = ClothingCategory.TShirt;
        item.Colour = ClothingColour.Red;
        item.Size = ClothingSize.Medium;
        item.Notes = "Has a comma, and a \"quote\"";
        item.ItemSeasons = new List<ItemSeason>
        {
            new() { Season = Season.Spring },
            new() { Season = Season.Summer }
        };
        item.WearLocation = WearLocation.Home;
        item.TimesWornTotal = 7;
        item.DateAdded = new DateTime(2026, 9, 15, 12, 0, 0, DateTimeKind.Utc);
        item.DateUpdated = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);
        item.Images = new List<ClothingItemImage>
        {
            new() { ImageGuid = primaryGuid, IsPrimary = true, SortOrder = 0 },
            new() { ImageGuid = secondGuid, IsPrimary = false, SortOrder = 1 }
        };

        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem> { item });

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Csv, null);

        // Assert
        using (new AssertionScope())
        {
            file.ContentType.Should().Be("text/csv");
            file.FileName.Should().Match($"wardrobe-export-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        var lines = Encoding.UTF8.GetString(file.Content)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(2);
        lines[0].Should().Be("Id,Name,Category,Colour,Size,Notes,Seasons,WearLocation,Favourited," +
            "DesiredTimesWornBeforeWash,TimesWornSinceWash,TimesWornTotal,LastWorn,DateAdded," +
            "DateUpdated,ImageGuids,PrimaryImageGuid");
        lines[1].Should().Be("1,\"Tricky, \"\"Quoted\"\" Shirt\",TShirt,Red,Medium," +
            "\"Has a comma, and a \"\"quote\"\"\",Spring; Summer,Home,False,0,0,7,," +
            "2026-09-15T12:00:00.0000000Z,2026-10-02T12:00:00.0000000Z," +
            $"{primaryGuid}; {secondGuid},{primaryGuid}");
    }

    [Test]
    public async Task CsvExport_EmptyWardrobe_HeaderOnly()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem>());

        // Act
        var file = await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Csv, null);

        // Assert
        var lines = Encoding.UTF8.GetString(file.Content)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(1);
        lines[0].Should().StartWith("Id,Name,Category");
    }

    #endregion

    #region Scoping

    [Test]
    public async Task BuildExportAsync_AlwaysQueriesOnlyTheRequestingUser()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem>());

        // Act
        await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Json, null);
        await _serviceToTest.BuildExportAsync(DefaultUserId, ExportFormat.Csv, Season.Fall);

        // Assert
        _mockRepo.Verify(r => r.GetAllAsync(DefaultUserId), Times.Exactly(2));
        _mockRepo.VerifyNoOtherCalls();
    }

    [Test]
    public async Task BuildExportAsync_UnknownFormat_Throws()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync(DefaultUserId)).ReturnsAsync(new List<ClothingItem>());

        // Act
        var act = async () => await _serviceToTest.BuildExportAsync(
            DefaultUserId, (ExportFormat)99, null);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    #endregion

    private static ClothingItem MakeItem(int id, string name) => new()
    {
        Id = id,
        Name = name,
        UserId = DefaultUserId,
        Category = ClothingCategory.None,
        Colour = ClothingColour.None,
        Size = ClothingSize.NotSpecified,
        WearLocation = WearLocation.None,
        DateAdded = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
        DateUpdated = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private static async Task<WardrobeExportDTO> ReadManifestAsync(ZipArchive archive)
    {
        var entry = archive.GetEntry("wardrobe.json");
        entry.Should().NotBeNull();
        await using var stream = entry!.Open();
        var manifest = await JsonSerializer.DeserializeAsync<WardrobeExportDTO>(stream, JsonOptions);
        manifest.Should().NotBeNull();
        return manifest!;
    }

    private static async Task<byte[]> ReadEntryAsync(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name);
        entry.Should().NotBeNull();
        await using var stream = entry!.Open();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        return memory.ToArray();
    }
}
