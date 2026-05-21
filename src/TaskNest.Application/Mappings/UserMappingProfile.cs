using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.User;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Application.Mappings;

public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        // User â†’ UserDto; AvatarUrl null ise Gravatar hesaplanÄ±r
        CreateMap<UserEntity, UserDto>()
            .ConstructUsing(s => new UserDto(
                s.Id,
                s.Email,
                s.FirstName,
                s.LastName,
                s.TenantRole,
                s.IsActive,
                s.AvatarUrl ?? GravatarHelper.GetUrl(s.Email, 200),
                s.LastLoginAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


