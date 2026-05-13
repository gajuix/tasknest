using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ITenantRepository : IGenericRepository<Tenant>
{
    /// <summary>Slug uniqueness kontrolü ve login akışı için kullanılır.</summary>
    Task<Tenant?> GetBySlugAsync(string slug, CancellationToken ct = default);
}
