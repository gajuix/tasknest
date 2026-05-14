namespace TaskNest.Application.Auth.DTOs;

public record RegisterTenantDto(
    string CompanyName,
    string Slug,
    string OwnerEmail,
    string OwnerPassword,
    string OwnerFirstName,
    string OwnerLastName);
