using TaskNest.Core.Interfaces;

namespace TaskNest.Infrastructure.MultiTenancy;

/// <summary>
/// Scoped lifetime ile DI'a kayıt edilir.
/// Her HTTP isteği için ayrı instance oluşturulur; TenantResolutionMiddleware SetTenant çağırır.
/// </summary>
public class TenantProvider : ITenantProvider
{
    private Guid? _tenantId;

    public Guid? TenantId => _tenantId;

    public void SetTenant(Guid tenantId)
    {
        _tenantId = tenantId;
    }

    public bool IsAnonymous => !_tenantId.HasValue;
}
