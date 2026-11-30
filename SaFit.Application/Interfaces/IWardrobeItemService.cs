using SaFit.Application.Common;
using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

// Контракт сервиса вещей. Владелец берётся из ICurrentUser: обычный пользователь видит и правит
// только свои вещи, Admin/Moderator — любые.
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
