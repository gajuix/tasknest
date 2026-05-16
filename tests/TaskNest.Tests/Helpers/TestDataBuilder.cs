using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using ProjectEntity = TaskNest.Core.Entities.Project;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Tests.Helpers;

/// <summary>Test fixture'ları için önceden yapılandırılmış entity'ler üretir.</summary>
public static class TestDataBuilder
{
    public static Tenant BuildTenant(string slug = "test-tenant", string companyName = "Test Company") =>
        new()
        {
            Id = Guid.NewGuid(),
            CompanyName = companyName,
            Slug = slug,
            Plan = TenantPlan.Free,
            IsActive = true,
        };

    public static UserEntity BuildUser(
        Guid tenantId,
        string email = "test@example.com",
        string role = TenantRoles.Owner,
        string passwordHash = "$2a$11$testhashedpassword123456789012345678901234567") =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = email,
            PasswordHash = passwordHash,
            FirstName = "Test",
            LastName = "User",
            TenantRole = role,
            IsActive = true,
        };

    public static (Tenant Tenant, UserEntity Owner) BuildTenantWithOwner(
        string slug = "test-tenant",
        string email = "owner@example.com")
    {
        var tenant = BuildTenant(slug);
        var owner = BuildUser(tenant.Id, email, TenantRoles.Owner);
        owner.Tenant = tenant;
        return (tenant, owner);
    }

    public static WorkspaceEntity BuildWorkspace(Guid tenantId, Guid createdByUserId) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Test Workspace",
            CreatedByUserId = createdByUserId,
        };

    public static ProjectEntity BuildProject(Guid tenantId, Guid workspaceId, Guid createdByUserId) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            Name = "Test Project",
            CreatedByUserId = createdByUserId,
        };

    public static BoardEntity BuildBoard(Guid tenantId, Guid projectId, Guid createdByUserId) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            Name = "Test Board",
            Position = 100m,
            CreatedByUserId = createdByUserId,
        };

    public static ListEntity BuildList(Guid tenantId, Guid boardId, decimal position = 100m) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BoardId = boardId,
            Name = "To Do",
            Position = position,
        };

    public static TaskItem BuildTask(Guid tenantId, Guid listId, Guid projectId, Guid createdByUserId,
        decimal position = 100m) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ListId = listId,
            ProjectId = projectId,
            Title = "Test Task",
            Position = position,
            CreatedByUserId = createdByUserId,
            ExternalUuid = Guid.NewGuid().ToString(),
        };
}
