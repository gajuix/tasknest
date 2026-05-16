using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IUserRepository : IGenericRepository<User>
{
    /// <summary>E-posta ile kullanıcı arar (global unique check için tenant filtresi bypass edilir).</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>Login için kullanıcıyı Tenant ile birlikte getirir.</summary>
    Task<User?> GetByEmailWithTenantAsync(string email, CancellationToken ct = default);

    /// <summary>Sayfalanmış ve filtrelenmiş tenant üye listesi.</summary>
    Task<(IReadOnlyList<User> Users, int TotalCount)> GetPagedAsync(
        int page, int pageSize,
        string? search, string? tenantRole, bool? isActive,
        CancellationToken ct = default);

    /// <summary>Tenant'taki aktif Owner sayısı (son Owner koruma kontrolü için).</summary>
    Task<int> CountOwnersAsync(CancellationToken ct = default);

    /// <summary>Kullanıcının atandığı açık görev var mı?</summary>
    Task<bool> HasOpenTasksAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Kullanıcının tek Admin olduğu proje var mı? (silme engel kontrolü)</summary>
    Task<bool> HasSoleProjectAdminAsync(Guid userId, CancellationToken ct = default);
}
