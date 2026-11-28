using Microsoft.EntityFrameworkCore;
using WardrobeManager.Api.Database;
using WardrobeManager.Api.Database.Entities;
using WardrobeManager.Api.Repositories.Interfaces;

namespace WardrobeManager.Api.Repositories.Implementation;

public class ClothingRepository(DatabaseContext context) : GenericRepository<ClothingItem>(context), IClothingRepository
{
    // TS-021: soft-deleted items (DeletedAt != null) are excluded from the
    // normal reads. Only GetDeletedAsync / GetAsyncIncludingDeleted see them.
    public async Task<ClothingItem?> GetAsync(string userId, int itemId)
    {
        return await _dbSet.FirstOrDefaultAsync(item => item.Id == itemId && item.UserId == userId
            && item.DeletedAt == null);
    }
    public async Task<List<ClothingItem>> GetAllAsync(string userId)
    {
        return await _dbSet.Where(x => x.UserId == userId && x.DeletedAt == null).ToListAsync();
    }

    public async Task<List<ClothingItem>> GetDeletedAsync(string userId)
    {
        return await _dbSet.Where(x => x.UserId == userId && x.DeletedAt != null)
            .OrderByDescending(x => x.DeletedAt)
            .ToListAsync();
    }

    public async Task<ClothingItem?> GetAsyncIncludingDeleted(string userId, int itemId)
    {
        return await _dbSet.FirstOrDefaultAsync(item => item.Id == itemId && item.UserId == userId);
    }
}
