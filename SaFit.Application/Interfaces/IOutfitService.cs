using SaFit.Application.Common;
using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

public interface IOutfitService
{
    Task<IEnumerable<OutfitListDto>> GetAllAsync();
    Task<PagedResult<OutfitListDto>> GetPagedAsync(OutfitQueryParameters query);
    Task<OutfitResponseDto?> GetByIdAsync(Guid id);
    Task<OutfitResponseDto> CreateAsync(CreateOutfitDto dto);
    Task<OutfitResponseDto> UpdateAsync(Guid id, UpdateOutfitDto dto);
    Task DeleteAsync(Guid id);
}