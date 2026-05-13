using Microsoft.AspNetCore.Http;
using TaskNest.Core.Interfaces;

namespace TaskNest.Infrastructure.MultiTenancy;

/// <summary>
/// JWT doğrulamasından SONRA pipeline'a yerleştirilmeli.
/// Authenticated isteklerde "tenant_id" claim'ini okur ve TenantProvider'a set eder.
/// Anonymous endpoint'ler (register, login, davet token lookup) tenant olmadan çalışır.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantProvider tenantProvider)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
            if (Guid.TryParse(tenantIdClaim, out var tenantId))
            {
                tenantProvider.SetTenant(tenantId);
            }
        }

        await _next(context);
    }
}
