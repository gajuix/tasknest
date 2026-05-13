using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IUserRepository : IGenericRepository<User>
{
    /// <summary>E-posta ile kullanıcı arar (global unique check için tenant filtresi bypass edilir).</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>Login için kullanıcıyı Tenant ile birlikte getirir.</summary>
    Task<User?> GetByEmailWithTenantAsync(string email, CancellationToken ct = default);
}
