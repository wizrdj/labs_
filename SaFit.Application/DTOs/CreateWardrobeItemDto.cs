using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что КЛИЕНТ присылает при создании вещи. UserId здесь НЕТ — владелец берётся из токена (Лаба 4),
// подменить его через тело запроса нельзя.
public class CreateWardrobeItemDto
{
    public string PhotoUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Season Season { get; set; }
    public Formality Formality { get; set; }
}
