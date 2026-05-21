using AutoMapper;
using TaskNest.Application.DTOs.Attachment;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class AttachmentMappingProfile : Profile
{
    public AttachmentMappingProfile()
    {
        CreateMap<Attachment, AttachmentDto>()
            .ConstructUsing(s => new AttachmentDto(
                s.Id, s.TaskItemId, s.FileName, s.ContentType,
                s.SizeBytes, s.UploadedByUserId, s.Thumbnail, s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


