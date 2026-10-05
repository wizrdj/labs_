using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что клиент присылает при полном обновлении (PUT).
// UserId нет: владельца вещи не переназначают. Id приходит из маршрута (/{id}), а не из тела.
public class UpdateWardrobeItemDto
{
    public string PhotoUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Season Season { get; set; }
    public Formality Formality { get; set; }
}