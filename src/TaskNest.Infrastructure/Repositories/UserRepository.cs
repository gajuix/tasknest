using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(TaskNestDbContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        // Global query filter'ı bypass ederek globally unique email kontrolü
        return await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim() && !u.IsDeleted, ct);
    }

    public async Task<User?> GetByEmailWithTenantAsync(string email, CancellationToken ct = default)
    {
        return await _context.Users
            .IgnoreQueryFilters()
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim() && !u.IsDeleted && u.IsActive, ct);
    }

    public async Task<(IReadOnlyList<User> Users, int TotalCount)> GetPagedAsync(
        int page, int pageSize,
        string? search, string? tenantRole, bool? isActive,
        CancellationToken ct = default)
    {
        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower().Trim();
            query = query.Where(u =>
                u.Email.ToLower().Contains(s) ||
                u.FirstName.ToLower().Contains(s) ||
                u.LastName.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(tenantRole))
            query = query.Where(u => u.TenantRole == tenantRole);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (users, total);
    }

    public async Task<int> CountOwnersAsync(CancellationToken ct = default)
    {
        // Global filter TenantId'yi halleder
        return await _context.Users
            .CountAsync(u => u.TenantRole == TenantRoles.Owner && u.IsActive, ct);
    }

    public async Task<bool> HasOpenTasksAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .AnyAsync(t => t.AssigneeUserId == userId && !t.IsCompleted, ct);
    }

    public async Task<bool> HasSoleProjectAdminAsync(Guid userId, CancellationToken ct = default)
    {
        // Kullanıcının Admin olduğu projeleri bul
        var adminProjectIds = await _context.ProjectMembers
            .Where(pm => pm.UserId == userId && pm.Role == MembershipRoles.Admin)
            .Select(pm => pm.ProjectId)
            .ToListAsync(ct);

        // Bu projelerin herhangi birinde başka Admin var mı?
        foreach (var projectId in adminProjectIds)
        {
            var otherAdminCount = await _context.ProjectMembers
                .CountAsync(pm => pm.ProjectId == projectId
                               && pm.UserId != userId
                               && pm.Role == MembershipRoles.Admin, ct);
            if (otherAdminCount == 0) return true;
        }

        return false;
    }
}
