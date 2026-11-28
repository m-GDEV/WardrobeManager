using WardrobeManager.Api.Database.Entities;

namespace WardrobeManager.Api.Repositories.Interfaces;

public interface IClothingRepository : IGenericRepository<ClothingItem>
{
   Task<ClothingItem?> GetAsync(string userId, int itemId);
   Task<List<ClothingItem>> GetAllAsync(string userId);

   Task<List<ClothingItem>> GetDeletedAsync(string userId);

   // One item regardless of DeletedAt, for delete/restore/purge which need
   // to see soft-deleted rows. Still scoped to the owning user.
   Task<ClothingItem?> GetAsyncIncludingDeleted(string userId, int itemId);
}
