using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IInvitationRepository : IGenericRepository<InvitationToken>
{
    /// <summary>Aktif davet kontrolü — aynı email + tenant için kullanılmamış, süresi dolmamış davet var mı?</summary>
    Task<InvitationToken?> GetActiveByEmailAndTenantAsync(
        string email, Guid tenantId, CancellationToken ct = default);
}
