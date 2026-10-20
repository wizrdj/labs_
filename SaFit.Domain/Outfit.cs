namespace SaFit.Domain;

// Образ: подборка вещей пользователя, опционально привязанная к мероприятию.
public class Outfit : BaseEntity
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }
    public Event? Event { get; private set; }
    public Guid? EventId { get; private set; }
    public string Caption { get; private set; }

    // Реальная M2M-связь на вещи через промежуточную таблицу (с полем Position).
    // окончательно удалим в Фазе 6, когда сервис начнёт писать OutfitItem.
    public ICollection<OutfitItem> Items { get; private set; } = new List<OutfitItem>();

    public Outfit(Guid userId, Guid? eventId, string caption)
    {
        UserId = userId;
        EventId = eventId;
        Caption = caption;
    }

    public void UpdateDetails(Guid? eventId, string caption)
    {
        EventId = eventId;
        Caption = caption;
        UpdatedAt = DateTime.UtcNow;
    }

    // Бизнес-методы на самой сущности.
    public bool IsEmpty() => !Items.Any();

    
}
