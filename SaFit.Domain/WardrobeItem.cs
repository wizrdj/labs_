namespace SaFit.Domain;


// Enum'ы можно держать здесь же или вынести в отдельные файлы — как удобнее.
public enum Category
{
    Top,
    Bottom,
    Outerwear,
    Footwear
}

public enum Season {
    Winter, Spring, Summer, Autumn
}
public enum Formality {
    Casual, Smart, Formal
}

public class WardrobeItem : BaseEntity
{

    public User? User { get; private set; } 
    public Guid UserId { get; private set; }
    public string PhotoUrl { get; private set;}
    public string Color { get; private set;}
    
    public Category Category { get; private set; }
    public Season Season { get; private set; }
    public Formality Formality { get; private set; }

    // Строки M2M, где эта вещь участвует в образах.
    public ICollection<OutfitItem> OutfitItems { get; private set; } = new List<OutfitItem>();

    // Лаба 5: фото вещи — ссылка на загруженный файл (PhotoUrl остаётся для внешних ссылок).
    public Guid? PhotoFileId { get; private set; }
    public FileMetadata? PhotoFile { get; private set; }

    public void SetPhoto(Guid? fileId)
    {
        PhotoFileId = fileId;
        UpdatedAt = DateTime.UtcNow;
    }

    public WardrobeItem(Guid userId, string photoUrl, string color, Category category, Season season, Formality formality)
    {
        UserId = userId;
        PhotoUrl = photoUrl;
        Color = color;
        Category = category;
        Season = season;
        Formality = formality;
    }
        public bool IsSuitableFor(Season season)
        {
            return Season == season;
        }
        // Бизнес-метод: обновить изменяемые поля вещи. UserId и Id НЕ трогаем — владельца и ключ не меняют.
        public void UpdateDetails(string photoUrl, string color, Category category, Season season, Formality formality)
        {
            PhotoUrl = photoUrl;
            Color = color;
            Category = category;
            Season = season;
            Formality = formality;
            UpdatedAt = DateTime.UtcNow;
        }
}
