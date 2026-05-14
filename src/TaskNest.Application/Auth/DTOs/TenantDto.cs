namespace TaskNest.Application.Auth.DTOs;

public record TenantDto(Guid Id, string CompanyName, string Slug, string Plan);
