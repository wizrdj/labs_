using SaFit.Application.Common;
using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

// Контракт сервиса: что умеет слой приложения для вещей гардероба.
// Наружу (в контроллер) ходят ТОЛЬКО DTO — сущность WardrobeItem здесь не светится.
public interface IWardrobeItemService
{
    Task<IEnumerable<WardrobeItemListDto>> GetAllAsync();
    Task<IEnumerable<WardrobeItemListDto>> GetByUserAsync(Guid userId);
    Task<PagedResult<WardrobeItemListDto>> GetPagedAsync(WardrobeItemQueryParameters query);
    Task<WardrobeItemResponseDto?> GetByIdAsync(Guid id);
    Task<List<WardrobeCategoryCountDto>> GetStatsByCategoryAsync();
    Task<WardrobeItemResponseDto> CreateAsync(CreateWardrobeItemDto dto);
    Task<WardrobeItemResponseDto> UpdateAsync(Guid id, UpdateWardrobeItemDto dto);
    Task DeleteAsync(Guid id);

    Task<BulkOperationResult> BulkCreateAsync(IEnumerable<CreateWardrobeItemDto> dtos);
    Task<BulkOperationResult> BulkDeleteAsync(IEnumerable<Guid> ids);
}
