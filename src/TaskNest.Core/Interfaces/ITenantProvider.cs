namespace TaskNest.Core.Interfaces;

/// <summary>
/// Mevcut isteğin tenant bağlamını yönetir. Scoped lifetime ile DI'a kayıt edilir.
/// TenantResolutionMiddleware, JWT doğrulamasından sonra SetTenant çağırır.
/// </summary>
public interface ITenantProvider
{
    Guid? TenantId { get; }
    void SetTenant(Guid tenantId);
    bool IsAnonymous { get; }
}
