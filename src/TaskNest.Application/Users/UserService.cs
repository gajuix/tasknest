using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.User;
using TaskNest.Core.Constants;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Application.Users;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public UserService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PagedResultDto<UserDto>> GetPagedAsync(
        Guid currentUserId,
        int page, int pageSize,
        string? search, string? tenantRole, bool? isActive,
        CancellationToken ct = default)
    {
        var (users, total) = await _uow.Users.GetPagedAsync(
            page, pageSize, search, tenantRole, isActive, ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var items = _mapper.Map<IReadOnlyList<UserDto>>(users);

        return new PagedResultDto<UserDto>(items, total, page, pageSize, totalPages);
    }

    public async Task<UserDto> GetByIdAsync(
        Guid currentUserId, Guid targetUserId, CancellationToken ct = default)
    {
        // Global query filter TenantId izolasyonunu sağlar — cross-tenant → 404
        var user = await _uow.Users.GetByIdAsync(targetUserId, ct)
            ?? throw new EntityNotFoundException("User", targetUserId);

        return _mapper.Map<UserDto>(user);
    }

    /// <summary>
    /// Kullanıcı güncelleme — Yalnızca Owner yapabilir.
    /// Son Owner koruma kuralları:
    ///   - CANNOT_DEMOTE_LAST_OWNER: son Owner'ın rolü değiştirilemez
    ///   - CANNOT_DEACTIVATE_LAST_OWNER: son Owner deaktive edilemez
    /// </summary>
    public async Task<UserDto> UpdateAsync(
        Guid currentUserId, Guid targetUserId, UpdateUserDto dto, CancellationToken ct = default)
    {
        var currentUser = await _uow.Repository<UserEntity>()
            .FirstOrDefaultAsync(u => u.Id == currentUserId, ct);

        if (currentUser?.TenantRole != TenantRoles.Owner)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Kullanıcı güncelleme yalnızca Owner tarafından yapılabilir.");

        var target = await _uow.Users.GetByIdAsync(targetUserId, ct)
            ?? throw new EntityNotFoundException("User", targetUserId);

        // Son Owner koruması
        if (target.TenantRole == TenantRoles.Owner)
        {
            if (dto.TenantRole != TenantRoles.Owner)
            {
                var ownerCount = await _uow.Users.CountOwnersAsync(ct);
                if (ownerCount <= 1)
                    throw new BusinessRuleException("CANNOT_DEMOTE_LAST_OWNER",
                        "Tenant'ın son Owner'ı demote edilemez.");
            }

            if (!dto.IsActive && target.IsActive)
            {
                var ownerCount = await _uow.Users.CountOwnersAsync(ct);
                if (ownerCount <= 1)
                    throw new BusinessRuleException("CANNOT_DEACTIVATE_LAST_OWNER",
                        "Tenant'ın son Owner'ı devre dışı bırakılamaz.");
            }
        }

        target.FirstName = dto.FirstName.Trim();
        target.LastName = dto.LastName.Trim();
        target.TenantRole = dto.TenantRole;
        target.IsActive = dto.IsActive;

        _uow.Repository<UserEntity>().Update(target);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3: log activity here
        return _mapper.Map<UserDto>(target);
    }

    /// <summary>
    /// Kullanıcı silme — Yalnızca Owner yapabilir.
    /// Engel kuralları:
    ///   - CANNOT_DELETE_LAST_OWNER
    ///   - USER_HAS_OPEN_TASKS: açık görevler yeniden atanmalı
    ///   - USER_HAS_SOLE_OWNERSHIPS: tek admin olduğu projeler var
    /// </summary>
    public async Task DeleteAsync(
        Guid currentUserId, Guid targetUserId, CancellationToken ct = default)
    {
        var currentUser = await _uow.Repository<UserEntity>()
            .FirstOrDefaultAsync(u => u.Id == currentUserId, ct);

        if (currentUser?.TenantRole != TenantRoles.Owner)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Kullanıcı silme yalnızca Owner tarafından yapılabilir.");

        var target = await _uow.Users.GetByIdAsync(targetUserId, ct)
            ?? throw new EntityNotFoundException("User", targetUserId);

        // Son Owner silinemiyor
        if (target.TenantRole == TenantRoles.Owner)
        {
            var ownerCount = await _uow.Users.CountOwnersAsync(ct);
            if (ownerCount <= 1)
                throw new BusinessRuleException("CANNOT_DELETE_LAST_OWNER",
                    "Tenant'ın son Owner'ı silinemez.");
        }

        // Açık görev kontrolü
        var hasOpenTasks = await _uow.Users.HasOpenTasksAsync(targetUserId, ct);
        if (hasOpenTasks)
            throw new BusinessRuleException("USER_HAS_OPEN_TASKS",
                "Kullanıcının açık görevleri var. Önce görevleri başka birine atayın.");

        // Tek admin olduğu proje kontrolü
        var hasSoleAdmin = await _uow.Users.HasSoleProjectAdminAsync(targetUserId, ct);
        if (hasSoleAdmin)
            throw new BusinessRuleException("USER_HAS_SOLE_OWNERSHIPS",
                "Kullanıcı tek Admin olduğu projeler mevcut. Önce başka biri Admin yapın.");

        _uow.Repository<UserEntity>().Remove(target);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3: log activity here
    }
}
