using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что КЛИЕНТ присылает при создании вещи.
// Здесь НЕТ Id/CreatedAt/UpdatedAt — их проставляет сервер, не клиент.
public class CreateWardrobeItemDto
{
    public Guid UserId { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Season Season { get; set; }
    public Formality Formality { get; set; }
}