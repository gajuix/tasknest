using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Auth.Mappings;

public class AuthMappingProfile : Profile
{
    public AuthMappingProfile()
    {
        CreateMap<Tenant, TenantDto>()
            .ForMember(d => d.Plan, o => o.MapFrom(s => s.Plan.ToString()));

        CreateMap<User, UserInfoDto>()
            .ForMember(d => d.TenantSlug, o => o.MapFrom(s => s.Tenant != null ? s.Tenant.Slug : string.Empty))
            .ForMember(d => d.TenantCompanyName, o => o.MapFrom(s => s.Tenant != null ? s.Tenant.CompanyName : string.Empty))
            // AvatarUrl null ise Gravatar URL hesaplanır; DB'de null kalır
            .ForMember(d => d.AvatarUrl, o => o.MapFrom(s => s.AvatarUrl ?? ComputeGravatarUrl(s.Email)));
    }

    private static string ComputeGravatarUrl(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(normalized));
        var hash = Convert.ToHexString(bytes).ToLowerInvariant();
        return $"https://www.gravatar.com/avatar/{hash}?d=identicon&s=200";
    }
}
