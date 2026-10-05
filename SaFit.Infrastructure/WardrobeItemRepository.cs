using SaFit.Domain;


namespace SaFit.Infrastructure;

public class WardrobeItemRepository : FileStorageRepository<WardrobeItem>, IWardrobeItemRepository
{
    public WardrobeItemRepository(string filePath) : base(filePath)
    {
    }

    public async Task<IEnumerable<WardrobeItem>> FindByUserAsync(Guid userId)
    {
        return await FindAsync(x => x.UserId == userId);
    }
}