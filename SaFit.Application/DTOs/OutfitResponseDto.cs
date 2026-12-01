namespace SaFit.Application.DTOs;

// Полная карточка образа. Items — СВЯЗАННЫЕ данные (вещи по WardrobeItemIds),
// подтягиваются сервисом из репозитория вещей (демонстрация "GET по id со связанными данными").
public class OutfitResponseDto : SaFit.Application.Common.IOwnedResource
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? EventId { get; set; }
    public List<Guid> WardrobeItemIds { get; set; } = new();
    public string Caption { get; set; } = string.Empty;
    public List<WardrobeItemListDto> Items { get; set; } = new();
    // Лаба 5: прикреплённые изображения образа (фото/коллаж) — с URL превью и оригинала, размером и типом.
    public List<OutfitImageDto> Images { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}