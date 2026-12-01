using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

// Интеграция файлов с сущностями SaFit: фото вещи и галерея образа (Задание 4 лабы 5).
public interface IGalleryService
{
    Task<List<OutfitImageDto>> GetOutfitImagesAsync(Guid outfitId, CancellationToken ct = default);
    Task<OutfitImageDto> AttachToOutfitAsync(Guid outfitId, AttachImageDto dto, CancellationToken ct = default);
    Task DetachFromOutfitAsync(Guid outfitId, Guid fileId, bool deleteFile, CancellationToken ct = default);

    Task<WardrobeItemResponseDto> SetWardrobePhotoAsync(Guid wardrobeItemId, Guid? fileId, CancellationToken ct = default);
}
