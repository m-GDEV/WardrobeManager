using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories.Implementation;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Api.Tests.Repositories;

public class ClothingRepositoryTests
{
    private DatabaseContext _context;
    private ClothingRepository _repo;
    private const string DefaultUserId = "test-user-id";

    [SetUp]
    public async Task Setup()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new DatabaseContext(options);

        // ClothingRepository constructor only takes DatabaseContext
        _repo = new ClothingRepository(_context);

        // Seed a user so foreign key constraint is satisfied
        var user = new User { Id = DefaultUserId, UserName = "testuser" };
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
    }

    private async Task<ClothingItem> AddSampleItemAsync(string userId = DefaultUserId, string name = "T-Shirt")
    {
        var item = new ClothingItem(name, ClothingCategory.TShirt, Season.Fall,
            WearLocation.HomeAndOutside, false, 3, null)
        {
            UserId = userId
        };
        await _context.ClothingItems.AddAsync(item);
        await _context.SaveChangesAsync();
        return item;
    }

    #region GetAsync(userId, itemId)

    [Test]
    public async Task GetAsync_ByUserIdAndItemId_WhenExists_ReturnsItem()
    {
        // Arrange
        var item = await AddSampleItemAsync();

        // Act
        var result = await _repo.GetAsync(DefaultUserId, item.Id);

        // Assert
        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result!.Id.Should().Be(item.Id);
            result.UserId.Should().Be(DefaultUserId);
        }
    }

    [Test]
    public async Task GetAsync_ByUserIdAndItemId_WhenItemBelongsToDifferentUser_ReturnsNull()
    {
        // Arrange
        var item = await AddSampleItemAsync("different-user-id");

        // Act
        var result = await _repo.GetAsync(DefaultUserId, item.Id);

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetAsync_ByUserIdAndItemId_WhenItemDoesNotExist_ReturnsNull()
    {
        // Arrange - no items in database

        // Act
        var result = await _repo.GetAsync(DefaultUserId, 9999);

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetAsync_ByUserIdAndItemId_WhenItemIsDeleted_ReturnsNull()
    {
        // Arrange
        var item = await AddSampleItemAsync();
        item.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Act
        var result = await _repo.GetAsync(DefaultUserId, item.Id);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetAllAsync(userId)

    [Test]
    public async Task GetAllAsync_ByUserId_WhenItemsExist_ReturnsOnlyUsersItems()
    {
        // Arrange
        await AddSampleItemAsync(DefaultUserId, "T-Shirt 1");
        await AddSampleItemAsync(DefaultUserId, "T-Shirt 2");
        await AddSampleItemAsync("other-user-id", "Other T-Shirt");

        // Act
        var result = await _repo.GetAllAsync(DefaultUserId);

        // Assert
        using (new AssertionScope())
        {
            result.Should().HaveCount(2);
            result.Should().OnlyContain(i => i.UserId == DefaultUserId);
        }
    }

    [Test]
    public async Task GetAllAsync_ByUserId_WhenNoItemsExist_ReturnsEmptyList()
    {
        // Arrange - no items for this user

        // Act
        var result = await _repo.GetAllAsync(DefaultUserId);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetAllAsync_ByUserId_WhenAnItemIsDeleted_ExcludesIt()
    {
        // Arrange
        await AddSampleItemAsync(DefaultUserId, "T-Shirt 1");
        var deleted = await AddSampleItemAsync(DefaultUserId, "T-Shirt 2");
        deleted.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Act
        var result = await _repo.GetAllAsync(DefaultUserId);

        // Assert
        using (new AssertionScope())
        {
            result.Should().HaveCount(1);
            result.Should().OnlyContain(i => i.Name == "T-Shirt 1");
        }
    }

    #endregion

    #region GetDeletedAsync(userId)

    [Test]
    public async Task GetDeletedAsync_ByUserId_ReturnsOnlyDeletedItemsMostRecentFirst()
    {
        // Arrange
        await AddSampleItemAsync(DefaultUserId, "T-Shirt 1");
        var older = await AddSampleItemAsync(DefaultUserId, "T-Shirt 2");
        older.DeletedAt = DateTime.UtcNow.AddDays(-2);
        var newer = await AddSampleItemAsync(DefaultUserId, "T-Shirt 3");
        newer.DeletedAt = DateTime.UtcNow.AddDays(-1);
        await AddSampleItemAsync("other-user-id", "Other T-Shirt");
        await _context.SaveChangesAsync();

        // Act
        var result = await _repo.GetDeletedAsync(DefaultUserId);

        // Assert
        using (new AssertionScope())
        {
            result.Should().HaveCount(2);
            result.Should().OnlyContain(i => i.UserId == DefaultUserId && i.DeletedAt != null);
            result[0].Name.Should().Be("T-Shirt 3");
            result[1].Name.Should().Be("T-Shirt 2");
        }
    }

    [Test]
    public async Task GetDeletedAsync_ByUserId_WhenNothingDeleted_ReturnsEmptyList()
    {
        // Arrange
        await AddSampleItemAsync(DefaultUserId, "T-Shirt 1");

        // Act
        var result = await _repo.GetDeletedAsync(DefaultUserId);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetAsyncIncludingDeleted(userId, itemId)

    [Test]
    public async Task GetAsyncIncludingDeleted_WhenItemIsDeleted_ReturnsIt()
    {
        // Arrange
        var item = await AddSampleItemAsync();
        item.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Act
        var result = await _repo.GetAsyncIncludingDeleted(DefaultUserId, item.Id);

        // Assert
        using (new AssertionScope())
        {
            result.Should().NotBeNull();
            result!.Id.Should().Be(item.Id);
            result.DeletedAt.Should().NotBeNull();
        }
    }

    [Test]
    public async Task GetAsyncIncludingDeleted_WhenItemBelongsToDifferentUser_ReturnsNull()
    {
        // Arrange
        var item = await AddSampleItemAsync("different-user-id");
        item.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Act
        var result = await _repo.GetAsyncIncludingDeleted(DefaultUserId, item.Id);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region Seasons

    [Test]
    public async Task GetAllAsync_ReturnsSeasonsWithItems()
    {
        // Arrange
        await AddSampleItemWithSeasonsAsync(Season.Fall, Season.Winter);

        // Act
        var result = await _repo.GetAllAsync(DefaultUserId);

        // Assert
        result.Should().ContainSingle();
        result[0].ItemSeasons.Select(s => s.Season)
            .Should().BeEquivalentTo(new[] { Season.Fall, Season.Winter });
    }

    [Test]
    public async Task GetAsync_ReturnsSeasonsWithItem()
    {
        // Arrange
        var item = await AddSampleItemWithSeasonsAsync(Season.Spring, Season.Summer);

        // Act
        var result = await _repo.GetAsync(DefaultUserId, item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ItemSeasons.Select(s => s.Season)
            .Should().BeEquivalentTo(new[] { Season.Spring, Season.Summer });
    }

    [Test]
    public async Task Remove_ItemWithSeasons_DeletesSeasonRows()
    {
        // Arrange
        var item = await AddSampleItemWithSeasonsAsync(Season.Fall, Season.Winter);
        var tracked = await _repo.GetAsync(DefaultUserId, item.Id);

        // Act
        _repo.Remove(tracked!);
        await _repo.SaveAsync();

        // Assert
        (await _context.ItemSeasons.ToListAsync()).Should().BeEmpty();
        (await _context.ClothingItems.ToListAsync()).Should().BeEmpty();
    }

    [Test]
    public void ItemSeason_Constructor_SetsItemAndSeason()
    {
        // Arrange + Act
        var row = new ItemSeason(7, Season.Winter);

        // Assert
        using (new AssertionScope())
        {
            row.ClothingItemId.Should().Be(7);
            row.Season.Should().Be(Season.Winter);
        }
    }

    private async Task<ClothingItem> AddSampleItemWithSeasonsAsync(params Season[] seasons)
    {
        var item = await AddSampleItemAsync();
        item.ItemSeasons = seasons.Select(s => new ItemSeason { Season = s }).ToList();
        await _context.SaveChangesAsync();
        return item;
    }

    #endregion
}
