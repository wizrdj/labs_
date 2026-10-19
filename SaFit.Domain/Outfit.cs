namespace SaFit.Domain;

// Образ: подборка вещей пользователя, опционально привязанная к мероприятию.
// Связи хранятся по ID (UserId, EventId, список WardrobeItemId) — без навигационных ссылок на объекты.
public class Outfit : BaseEntity
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }
    public Event? Event { get; private set; }
    public Guid? EventId { get; private set; }
    public List<Guid> WardrobeItemIds { get; private set; }
    public string Caption { get; private set; }

    public Outfit(Guid userId, Guid? eventId, List<Guid> wardrobeItemIds, string caption)
    {
        UserId = userId;
        EventId = eventId;
        WardrobeItemIds = wardrobeItemIds ?? new List<Guid>();
        Caption = caption;
    }

    public void UpdateDetails(Guid? eventId, List<Guid> wardrobeItemIds, string caption)
    {
        EventId = eventId;
        WardrobeItemIds = wardrobeItemIds ?? new List<Guid>();
        Caption = caption;
        UpdatedAt = DateTime.UtcNow;
    }

    // Бизнес-методы на самой сущности.
    public bool IsEmpty() => WardrobeItemIds.Count == 0;

    public void AddItem(Guid wardrobeItemId)
    {
        if (!WardrobeItemIds.Contains(wardrobeItemId))
        {
            WardrobeItemIds.Add(wardrobeItemId);
            UpdatedAt = DateTime.UtcNow;
        }
    }
}