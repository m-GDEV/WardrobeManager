using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories.Interfaces;

namespace WardrobeManager.Api.Repositories.Implementation;

public class ClothingRepository(DatabaseContext context) : GenericRepository<ClothingItem>(context), IClothingRepository
{
    // Soft-deleted items (DeletedAt != null) are excluded from the normal
    // reads. Only GetDeletedAsync / GetAsyncIncludingDeleted see them.
    // The season rows and image rows travel with the item so the DTO can
    // list them.
    public async Task<ClothingItem?> GetAsync(string userId, int itemId)
    {
        return await _dbSet.Include(item => item.ItemSeasons)
            .Include(item => item.Images)
            .FirstOrDefaultAsync(item => item.Id == itemId && item.UserId == userId
            && item.DeletedAt == null);
    }
    public async Task<List<ClothingItem>> GetAllAsync(string userId)
    {
        return await _dbSet.Include(x => x.ItemSeasons)
            .Include(x => x.Images)
            .Where(x => x.UserId == userId && x.DeletedAt == null).ToListAsync();
    }

    public async Task<List<ClothingItem>> GetDeletedAsync(string userId)
    {
        return await _dbSet.Include(x => x.ItemSeasons)
            .Include(x => x.Images)
            .Where(x => x.UserId == userId && x.DeletedAt != null)
            .OrderByDescending(x => x.DeletedAt)
            .ToListAsync();
    }

    public async Task<ClothingItem?> GetAsyncIncludingDeleted(string userId, int itemId)
    {
        return await _dbSet.Include(item => item.ItemSeasons)
            .Include(item => item.Images)
            .FirstOrDefaultAsync(item => item.Id == itemId && item.UserId == userId);
    }
}
