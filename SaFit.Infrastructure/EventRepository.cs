using SaFit.Domain;


namespace SaFit.Infrastructure;

public class EventRepository : FileStorageRepository<Event>, IEventRepository
{
    public EventRepository(string filePath) : base(filePath)
    {
    }

    public async Task<IEnumerable<Event>> FindByUserAsync(Guid userId)
    {
        return await FindAsync(x => x.UserId == userId);
    }
}