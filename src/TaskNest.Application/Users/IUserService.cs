using TaskNest.Application.Common;
using TaskNest.Application.DTOs.User;

namespace TaskNest.Application.Users;

public interface IUserService
{
    Task<PagedResultDto<UserDto>> GetPagedAsync(
        Guid currentUserId,
        int page, int pageSize,
        string? search, string? tenantRole, bool? isActive,
        CancellationToken ct = default);

    Task<UserDto> GetByIdAsync(Guid currentUserId, Guid targetUserId, CancellationToken ct = default);

    /// <summary>Kullanıcı bilgilerini günceller. Yalnızca Owner yapabilir.</summary>
    Task<UserDto> UpdateAsync(Guid currentUserId, Guid targetUserId, UpdateUserDto dto, CancellationToken ct = default);

    /// <summary>Kullanıcıyı soft-delete yapar. Yalnızca Owner yapabilir.</summary>
    Task DeleteAsync(Guid currentUserId, Guid targetUserId, CancellationToken ct = default);
}
