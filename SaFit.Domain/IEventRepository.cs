namespace SaFit.Domain;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id);
    Task DeleteAsync(Guid id);

    Task<Event> CreateAsync(Event item);
    Task<Event> UpdateAsync(Event item);
    
    Task<IEnumerable<Event>> GetAllAsync();
    
    Task<IEnumerable<Event>> FindByUserAsync(Guid userId);
}