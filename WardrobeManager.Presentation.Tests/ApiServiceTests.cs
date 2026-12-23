using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Moq;
using Moq.Protected;
using WardrobeManager.Presentation.Services.Implementation;
using WardrobeManager.Presentation.Services.Interfaces;
using WardrobeManager.Shared.Models;

namespace WardrobeManager.Presentation.Tests;

public class ApiServiceTests
{
    private Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly string _apiEndPoint = "http://localhost:3000";
    private IApiService _apiService;
    private Mock<HttpMessageHandler> _mockHandler;

    [SetUp]
    public void Setup()
    {
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _mockHandler = new Mock<HttpMessageHandler>();
        // Create a real HttpClient that uses your Mock Handler
        var httpClient = new HttpClient(_mockHandler.Object)
        {
            BaseAddress = new Uri(_apiEndPoint)
        };

        // Tell the mock factory to return this client when "Auth" is requested
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("Auth"))
            .Returns(httpClient);

        _apiService = new ApiService(_apiEndPoint, _mockHttpClientFactory.Object);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _apiService.DisposeAsync();
    }

    [Test]
    public async Task DoesAdminUserExists_Does_FunctionsCorrectly()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = JsonContent.Create(true)
        };
        // 2. Setup the Handler to return our mockResponse
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null && 
                    req.RequestUri.AbsolutePath.Contains("/does-admin-user-exist")
                ), 
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);
        // Act
        var res = await _apiService.DoesAdminUserExist();
        // Assert
        _mockHttpClientFactory.Verify(s => s.CreateClient("Auth"), Times.Once);
        res.Should().Be(true);
    }

    [Test]
    public async Task DoesAdminUserExists_DoesNotExist_FunctionsCorrectly()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.NotFound
        };
        // 2. Setup the Handler to return our mockResponse
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null && 
                    req.RequestUri.AbsolutePath.Contains("/does-admin-user-exist")
                    ), 
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);
        // Act
        // Assert
        await _apiService.Invoking(s => s.DoesAdminUserExist()).Should().ThrowAsync<HttpRequestException>();
        _mockHttpClientFactory.Verify(s => s.CreateClient("Auth"), Times.Once);
    }

    [Test]
    public async Task CheckApiConnection_WhenApiIsUp_ReturnsTrue()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/ping")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.CheckApiConnection();

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task CheckApiConnection_WhenApiIsDown_ReturnsFalse()
    {
        // Arrange - simulate a connection failure
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        var result = await _apiService.CheckApiConnection();

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task AddLog_WhenCalled_PostsToAddLogEndpoint()
    {
        // Arrange
        var logDto = new WardrobeManager.Shared.DTOs.LogDTO
        {
            Title = "Test",
            Description = "Test description",
            Type = WardrobeManager.Shared.Enums.LogType.Info,
            Origin = WardrobeManager.Shared.Enums.LogOrigin.Frontend
        };
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/add-log")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.AddLog(logDto);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task CreateAdminUserIfMissing_WhenSuccessful_ReturnsTrueWithMessage()
    {
        // Arrange
        var credentials = new AuthenticationCredentialsModel()
        {
            Email = "admin@test.com",
            Password = "SecurePass1!"
        };
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.Created,
            Content = new StringContent(string.Empty)
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/create-admin-user-if-missing")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.CreateAdminUserIfMissing(credentials);

        // Assert
        using (new FluentAssertions.Execution.AssertionScope())
        {
            result.Success.Should().BeTrue();
            result.Message.Should().Be("Admin user created!");
        }
    }

    [Test]
    public async Task CreateAdminUserIfMissing_WhenAdminAlreadyExists_ReturnsFalseWithMessage()
    {
        // Arrange
        var credentials = new AuthenticationCredentialsModel
        {
            Email = "admin@test.com",
            Password = "SecurePass1!"
        };
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.Conflict,
            Content = new StringContent("Admin user already exists!")
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/create-admin-user-if-missing")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.CreateAdminUserIfMissing(credentials);

        // Assert
        using (new FluentAssertions.Execution.AssertionScope())
        {
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Admin user already exists!");
        }
    }

    [Test]
    public async Task GetAllClothingItemsAsync_WhenCalled_ReturnsClothingItems()
    {
        // Arrange
        var items = new List<WardrobeManager.Shared.DTOs.ClothingItemDTO>
        {
            new WardrobeManager.Shared.DTOs.ClothingItemDTO { Id = 1, Name = "T-Shirt" },
            new WardrobeManager.Shared.DTOs.ClothingItemDTO { Id = 2, Name = "Jeans" }
        };
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = JsonContent.Create(items)
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.GetAllClothingItemsAsync();

        // Assert
        result.Should().HaveCount(2);
    }

    [Test]
    public async Task AddNewClothingItemAsync_WhenCalled_PostsToClothingAddEndpoint()
    {
        // Arrange
        var newItem = new WardrobeManager.Shared.DTOs.NewClothingItemDTO
        {
            Name = "My T-Shirt",
            Category = WardrobeManager.Shared.Enums.ClothingCategory.TShirt
        };
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/add")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.AddNewClothingItemAsync(newItem)).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/add")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task EditClothingItemAsync_WhenCalled_PostsToClothingEditEndpoint()
    {
        // Arrange
        var editedItem = new WardrobeManager.Shared.DTOs.EditedClothingItemDTO
        {
            Id = 1,
            Name = "My T-Shirt",
            Category = WardrobeManager.Shared.Enums.ClothingCategory.TShirt,
            Colour = WardrobeManager.Shared.Enums.ClothingColour.Blue,
            Notes = "Edited notes"
        };
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/edit")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.EditClothingItemAsync(editedItem)).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/edit")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task DeleteClothingItemAsync_WhenCalled_PostsToClothingDeleteEndpoint()
    {
        // Arrange
        var itemId = 42;
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/delete")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.DeleteClothingItemAsync(itemId)).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/delete")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task GetDeletedClothingItemsAsync_WhenCalled_GetsFromClothingDeletedEndpoint()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = JsonContent.Create(new List<WardrobeManager.Shared.DTOs.ClothingItemDTO>())
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/deleted")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.GetDeletedClothingItemsAsync()).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/deleted")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task RestoreClothingItemAsync_WhenCalled_PostsToClothingRestoreEndpoint()
    {
        // Arrange
        var itemId = 42;
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/restore")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.RestoreClothingItemAsync(itemId)).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/restore")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task PurgeClothingItemAsync_WhenCalled_PostsToClothingPurgeEndpoint()
    {
        // Arrange
        var itemId = 42;
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/purge")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act & Assert (no exception = success)
        await _apiService.Invoking(s => s.PurgeClothingItemAsync(itemId)).Should().NotThrowAsync();
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/purge")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task AddImagesToItemAsync_WhenCalled_PostsToAddImagesEndpoint()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/add-images")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        await _apiService.AddImagesToItemAsync(42, new List<string> { "YQ==", "Yg==" });

        // Assert
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/add-images")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task SetPrimaryImageAsync_WhenCalled_PostsToSetPrimaryImageEndpoint()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/set-primary-image")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        await _apiService.SetPrimaryImageAsync(42, Guid.NewGuid());

        // Assert
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/set-primary-image")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task DeleteImageAsync_WhenCalled_PostsToDeleteImageEndpoint()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/clothing/delete-image")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        await _apiService.DeleteImageAsync(42, Guid.NewGuid());

        // Assert
        _mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.AbsolutePath.Contains("/clothing/delete-image")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task GetWardrobeExportAsync_WhenCalled_ReturnsBytesFromExportEndpoint()
    {
        // Arrange
        var expectedBytes = new byte[] { 1, 2, 3, 4 };
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new ByteArrayContent(expectedBytes)
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.PathAndQuery == "/clothing/export?format=json"),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.GetWardrobeExportAsync("json", null);

        // Assert
        result.Should().Equal(expectedBytes);
    }

    [Test]
    public async Task GetWardrobeExportAsync_WithSeason_IncludesSeasonInQuery()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new ByteArrayContent(new byte[] { 9 })
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.PathAndQuery == "/clothing/export?format=csv&season=Fall"),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.GetWardrobeExportAsync("csv", WardrobeManager.Shared.Enums.Season.Fall);

        // Assert
        result.Should().Equal(new byte[] { 9 });
    }

    [Test]
    public async Task GetWardrobeExportAsync_WhenApiFails_Throws()
    {
        // Arrange
        var mockResponse = new HttpResponseMessage { StatusCode = HttpStatusCode.Unauthorized };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var act = async () => await _apiService.GetWardrobeExportAsync("json", null);

        // Assert
        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Test]
    public async Task GetExceptionLogsAsync_WhenApiReturnsLogs_ReturnsThem()
    {
        // Arrange
        var logs = new List<WardrobeManager.Shared.DTOs.LogDTO>
        {
            new() { Id = 1, Title = "Crash", Description = "boom", Type = WardrobeManager.Shared.Enums.LogType.UncaughtException, Origin = WardrobeManager.Shared.Enums.LogOrigin.Backend }
        };
        var mockResponse = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = JsonContent.Create(logs)
        };
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri != null &&
                    req.RequestUri.AbsolutePath.Contains("/logs/exceptions")
                ),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(mockResponse);

        // Act
        var result = await _apiService.GetExceptionLogsAsync();

        // Assert
        result.Should().BeEquivalentTo(logs);
    }

    [Test]
    public async Task GetAllClothingItemsAsync_WhenApiUnreachable_ReturnsEmptyList()
    {
        // Arrange - simulate the backend being offline
        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        var result = await _apiService.GetAllClothingItemsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetDeletedClothingItemsAsync_WhenApiUnreachable_ReturnsEmptyList()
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
        var result = await _apiService.GetDeletedClothingItemsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetExceptionLogsAsync_WhenApiUnreachable_ReturnsEmptyList()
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
        var result = await _apiService.GetExceptionLogsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task DoesAdminUserExist_WhenApiUnreachable_ReturnsFalse()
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
        var result = await _apiService.DoesAdminUserExist();

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task GetWardrobeExportAsync_WhenApiUnreachable_ReturnsEmptyArray()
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
        var result = await _apiService.GetWardrobeExportAsync("json", null);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task AddLog_WhenApiUnreachable_ReturnsServiceUnavailable()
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
        var logDto = new WardrobeManager.Shared.DTOs.LogDTO
        {
            Title = "Test",
            Description = "Test description",
            Type = WardrobeManager.Shared.Enums.LogType.Info,
            Origin = WardrobeManager.Shared.Enums.LogOrigin.Frontend
        };

        // Act
        var result = await _apiService.AddLog(logDto);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task CreateAdminUserIfMissing_WhenApiUnreachable_ReturnsFailure()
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
        var credentials = new AuthenticationCredentialsModel
        {
            Email = "admin@test.com",
            Password = "SecurePass1!"
        };

        // Act
        var result = await _apiService.CreateAdminUserIfMissing(credentials);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Unable to reach the server.");
    }

    [Test]
    public async Task WriteOperations_WhenApiUnreachable_DoNotThrow()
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
        var act = async () =>
        {
            await _apiService.AddNewClothingItemAsync(new WardrobeManager.Shared.DTOs.NewClothingItemDTO());
            await _apiService.EditClothingItemAsync(new WardrobeManager.Shared.DTOs.EditedClothingItemDTO());
            await _apiService.DeleteClothingItemAsync(1);
            await _apiService.RestoreClothingItemAsync(1);
            await _apiService.PurgeClothingItemAsync(1);
            await _apiService.AddImagesToItemAsync(1, []);
            await _apiService.SetPrimaryImageAsync(1, Guid.NewGuid());
            await _apiService.DeleteImageAsync(1, Guid.NewGuid());
        };

        // Assert
        await act.Should().NotThrowAsync();
    }
}
