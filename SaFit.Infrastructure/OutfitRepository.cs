using SaFit.Domain;

namespace SaFit.Infrastructure;

public class OutfitRepository : FileStorageRepository<Outfit>, IOutfitRepository
{
    public OutfitRepository(string filePath) : base(filePath)
    {
    }

    public async Task<IEnumerable<Outfit>> FindByUserAsync(Guid userId)
    {
        return await FindAsync(x => x.UserId == userId);
    }
}