using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Endpoints;
using WardrobeManager.Api.Services.Interfaces;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Endpoints;

public class ClothingExportEndpointsTests
{
    private Mock<IWardrobeExportService> _mockExportService;

    [SetUp]
    public void Setup()
    {
        _mockExportService = new Mock<IWardrobeExportService>();
    }

    private static DefaultHttpContext ContextFor(string userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items["user"] = new User { Id = userId };
        return httpContext;
    }

    [Test]
    public async Task Export_NoParams_ReturnsJsonZipForTheUser()
    {
        // Arrange
        var bytes = new byte[] { 1, 2, 3 };
        _mockExportService
            .Setup(s => s.BuildExportAsync("test-user-id", ExportFormat.Json, null))
            .ReturnsAsync(new ExportFile(bytes, "application/zip", "wardrobe-export-2026-11-28.zip"));

        // Act
        var result = await ClothingEndpoints.ExportClothingAsync(
            null, null, ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        var fileResult = result as FileContentHttpResult;
        using (new AssertionScope())
        {
            fileResult.Should().NotBeNull();
            fileResult!.FileContents.ToArray().Should().Equal(bytes);
            fileResult.ContentType.Should().Be("application/zip");
            fileResult.FileDownloadName.Should().Be("wardrobe-export-2026-11-28.zip");
        }
    }

    [Test]
    public async Task Export_CsvFormat_ReturnsCsvFile()
    {
        // Arrange
        var bytes = new byte[] { 4, 5 };
        _mockExportService
            .Setup(s => s.BuildExportAsync("test-user-id", ExportFormat.Csv, null))
            .ReturnsAsync(new ExportFile(bytes, "text/csv", "wardrobe-export-2026-11-28.csv"));

        // Act
        var result = await ClothingEndpoints.ExportClothingAsync(
            "csv", null, ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        var fileResult = result as FileContentHttpResult;
        using (new AssertionScope())
        {
            fileResult.Should().NotBeNull();
            fileResult!.ContentType.Should().Be("text/csv");
            fileResult.FileDownloadName.Should().Be("wardrobe-export-2026-11-28.csv");
        }
    }

    [Test]
    public async Task Export_SeasonFilter_PassesSeasonToService()
    {
        // Arrange
        _mockExportService
            .Setup(s => s.BuildExportAsync("test-user-id", ExportFormat.Json, Season.Fall))
            .ReturnsAsync(new ExportFile([], "application/zip", "wardrobe-export-2026-11-28.zip"));

        // Act
        var result = await ClothingEndpoints.ExportClothingAsync(
            "JSON", "fall", ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        result.Should().BeOfType<FileContentHttpResult>();
        _mockExportService.Verify(
            s => s.BuildExportAsync("test-user-id", ExportFormat.Json, Season.Fall), Times.Once);
    }

    [Test]
    public async Task Export_UnknownFormat_ReturnsBadRequest()
    {
        // Act
        var result = await ClothingEndpoints.ExportClothingAsync(
            "xml", null, ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
        _mockExportService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Export_UnknownSeason_ReturnsBadRequest()
    {
        // Act
        var result = await ClothingEndpoints.ExportClothingAsync(
            null, "Autumn", ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
        _mockExportService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Export_SeasonNone_ReturnsBadRequest()
    {
        // Act — None is not a season to filter by; only base seasons filter.
        var result = await ClothingEndpoints.ExportClothingAsync(
            null, "None", ContextFor("test-user-id"), _mockExportService.Object);

        // Assert
        result.Should().BeOfType<BadRequest<string>>();
        _mockExportService.VerifyNoOtherCalls();
    }
}
