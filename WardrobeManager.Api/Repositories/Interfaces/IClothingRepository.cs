using WardrobeManager.Api.Database.Entities;

namespace WardrobeManager.Api.Repositories.Interfaces;

public interface IClothingRepository : IGenericRepository<ClothingItem>
{
   Task<ClothingItem?> GetAsync(string userId, int itemId);
   Task<List<ClothingItem>> GetAllAsync(string userId);

   // TS-021: soft-deleted items only (most recently deleted first).
   Task<List<ClothingItem>> GetDeletedAsync(string userId);

   // TS-021: one item regardless of DeletedAt, for delete/restore/purge
   // which need to see soft-deleted rows. Still scoped to the owning user.
   Task<ClothingItem?> GetAsyncIncludingDeleted(string userId, int itemId);
}
