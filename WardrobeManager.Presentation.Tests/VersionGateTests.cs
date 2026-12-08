using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Moq;
using Moq.Protected;
using WardrobeManager.Presentation.Services;
using WardrobeManager.Shared;

namespace WardrobeManager.Presentation.Tests;

public class VersionGateTests
{
    private Mock<HttpMessageHandler> _mockHandler;
    private HttpClient _httpClient;

    [SetUp]
    public void Setup()
    {
        _mockHandler = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_mockHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:3000")
        };
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
    }

    private void SetupVersionResponse(string? version, HttpStatusCode status = HttpStatusCode.OK)
    {
        var response = new HttpResponseMessage
        {
            StatusCode = status,
            Content = JsonContent.Create(version)
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(response);
    }

    [Test]
    public async Task CheckAsync_WhenServerVersionMatches_DoesNotMismatch()
    {
        // Arrange
        SetupVersionResponse(AppVersion.Current);

        // Act
        var result = await VersionGate.CheckAsync(_httpClient);

        // Assert
        result.Mismatched.Should().BeFalse();
        result.ServerVersion.Should().Be(AppVersion.Current);
    }

    [Test]
    public async Task CheckAsync_WhenServerVersionDiffers_MismatchesWithServerVersion()
    {
        // Arrange
        SetupVersionResponse("v9.9.9");

        // Act
        var result = await VersionGate.CheckAsync(_httpClient);

        // Assert
        result.Mismatched.Should().BeTrue();
        result.ServerVersion.Should().Be("v9.9.9");
    }

    [Test]
    public async Task CheckAsync_WhenServerVersionHasLeadingV_DoesNotMismatch()
    {
        // Arrange
        SetupVersionResponse("v" + AppVersion.Normalize(AppVersion.Current));

        // Act
        var result = await VersionGate.CheckAsync(_httpClient);

        // Assert
        result.Mismatched.Should().BeFalse();
    }

    [Test]
    public async Task CheckAsync_WhenServerIsUnreachable_DoesNotMismatch()
    {
        // Arrange
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        var result = await VersionGate.CheckAsync(_httpClient);

        // Assert
        result.Mismatched.Should().BeFalse();
        result.ServerVersion.Should().BeNull();
    }

    [Test]
    public async Task CheckAsync_WhenServerReturnsError_DoesNotMismatch()
    {
        // Arrange
        SetupVersionResponse(null, HttpStatusCode.InternalServerError);

        // Act
        var result = await VersionGate.CheckAsync(_httpClient);

        // Assert
        result.Mismatched.Should().BeFalse();
    }
}
