using AutoMapper;
using TaskNest.Application.DTOs.User;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class InvitationMappingProfile : Profile
{
    public InvitationMappingProfile()
    {
        CreateMap<InvitationToken, InvitationDto>()
            .ConstructUsing(s => new InvitationDto(
                s.Id,
                s.Email,
                s.FirstName,
                s.LastName,
                s.TenantRole,
                s.ExpiresAt,
                s.IsUsed,
                s.TenantId,
                s.InvitedByUserId))
            .ForAllMembers(opt => opt.Ignore());
    }
}


