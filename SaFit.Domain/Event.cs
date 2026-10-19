namespace SaFit.Domain;

public enum EventType
{
    Interview,
    Date,
    Party,
    Meeting,
    Other
}

public class Event : BaseEntity
{
    public User? User { get; private set; }

    public Guid UserId { get; private set; }
    public string Title { get; private set; }
    public EventType Type { get; private set; }
    public DateTime Date { get; private set; }
    public string? DressCode { get; private set; }
    public ICollection<Outfit> Outfits { get; private set; } = new List<Outfit>();

    
    public Event(Guid userId, string title, EventType type, DateTime date, string? dressCode)
    {
        UserId = userId;
        Title = title;
        Type = type;
        Date = date;
        DressCode = dressCode;
    }
    
    public bool IsExpired() => Date < DateTime.UtcNow;

    public void UpdateDetails(string title, EventType type, DateTime date, string? dressCode)
    {
        Title = title;
        Type = type;
        Date = date;
        DressCode = dressCode;
        UpdatedAt = DateTime.UtcNow;
    }
}