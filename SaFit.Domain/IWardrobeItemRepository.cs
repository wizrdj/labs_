
namespace SaFit.Domain;

public interface IWardrobeItemRepository
{
    Task<WardrobeItem?> GetByIdAsync(Guid id);
    Task DeleteAsync(Guid id);

    Task<WardrobeItem> CreateAsync(WardrobeItem item);
    Task<WardrobeItem> UpdateAsync(WardrobeItem item);
    
    Task<IEnumerable<WardrobeItem>> GetAllAsync();
    
    Task<IEnumerable<WardrobeItem>> FindByUserAsync(Guid userId);
}
