namespace SaFit.Domain;

public interface IOutfitRepository
{
    Task<Outfit?> GetByIdAsync(Guid id);
    Task DeleteAsync(Guid id);

    Task<Outfit> CreateAsync(Outfit outfit);
    Task<Outfit> UpdateAsync(Outfit outfit);

    Task<IEnumerable<Outfit>> GetAllAsync();

    Task<IEnumerable<Outfit>> FindByUserAsync(Guid userId);
}