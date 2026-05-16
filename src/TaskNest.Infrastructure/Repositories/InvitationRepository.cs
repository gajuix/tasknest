using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class InvitationRepository : GenericRepository<InvitationToken>, IInvitationRepository
{
    public InvitationRepository(TaskNestDbContext context) : base(context) { }

    public async Task<InvitationToken?> GetActiveByEmailAndTenantAsync(
        string email, Guid tenantId, CancellationToken ct = default)
    {
        return await _context.InvitationTokens
            .FirstOrDefaultAsync(it =>
                it.TenantId == tenantId &&
                it.Email == email.ToLower().Trim() &&
                !it.IsUsed &&
                it.ExpiresAt > DateTime.UtcNow, ct);
    }
}
