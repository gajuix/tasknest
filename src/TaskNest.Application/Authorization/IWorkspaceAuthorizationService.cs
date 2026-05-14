namespace TaskNest.Application.Authorization;

/// <summary>
/// Workspace ve Project erişim/yönetim yetki kontrolleri.
/// Defence-in-depth: her service metodunun başında çağrılır.
/// Cross-tenant saldırıları: var olmayan veya erişilemeyen kaynaklar → 404 (bilgi sızdırma engeli).
/// </summary>
public interface IWorkspaceAuthorizationService
{
    Task<bool> CanAccessWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default);
    Task<bool> CanManageWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default);
    Task<bool> CanAccessProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);
    Task<bool> CanManageProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);

    /// <summary>Erişim yoksa EntityNotFoundException (404) fırlatır.</summary>
    Task EnsureCanAccessWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default);

    /// <summary>Erişim yoksa 404; erişim var ama yetki yoksa ForbiddenException (403) fırlatır.</summary>
    Task EnsureCanManageWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default);

    Task EnsureCanAccessProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);
    Task EnsureCanManageProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);
}
