using TaskNest.Application.DTOs.List;

namespace TaskNest.Application.Lists;

public interface IListService
{
    Task<ListDto> CreateAsync(Guid userId, CreateListDto dto, CancellationToken ct = default);
    Task<ListDto> UpdateAsync(Guid userId, Guid listId, UpdateListDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid listId, bool force, CancellationToken ct = default);
    Task<ListDto> UpdatePositionAsync(Guid userId, Guid listId, ListPositionDto dto, CancellationToken ct = default);
    Task ReorderAsync(Guid userId, ReorderListsDto dto, CancellationToken ct = default);
}
