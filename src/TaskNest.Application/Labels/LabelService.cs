using AutoMapper;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Label;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.Labels;

public class LabelService : ILabelService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;

    public LabelService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<LabelDto>> GetByProjectAsync(
        Guid userId, Guid projectId, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, projectId, ct);
        var labels = await _uow.Labels.GetByProjectAsync(projectId, ct);
        return _mapper.Map<IReadOnlyList<LabelDto>>(labels);
    }

    public async Task<LabelDto> CreateAsync(Guid userId, CreateLabelDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, dto.ProjectId, ct);

        // (ProjectId, Name) unique kontrolü
        var exists = await _uow.Labels.ExistsByNameAsync(dto.ProjectId, dto.Name.Trim(), ct);
        if (exists)
            throw new ConflictException("DUPLICATE_LABEL_NAME",
                $"'{dto.Name}' adında bir etiket bu projede zaten mevcut.");

        var label = new Label
        {
            ProjectId = dto.ProjectId,
            Name = dto.Name.Trim(),
            Color = dto.Color,
        };
        await _uow.Repository<Label>().AddAsync(label, ct);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<LabelDto>(label);
    }

    public async Task<LabelDto> UpdateAsync(
        Guid userId, Guid labelId, UpdateLabelDto dto, CancellationToken ct = default)
    {
        var label = await _uow.Labels.GetByIdAsync(labelId, ct)
            ?? throw new EntityNotFoundException("Label", labelId);

        await _auth.EnsureCanAccessProjectAsync(userId, label.ProjectId, ct);

        // Yeni ad farklıysa uniqueness kontrolü
        if (!string.Equals(label.Name, dto.Name.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var exists = await _uow.Labels.ExistsByNameAsync(label.ProjectId, dto.Name.Trim(), ct);
            if (exists)
                throw new ConflictException("DUPLICATE_LABEL_NAME",
                    $"'{dto.Name}' adında bir etiket bu projede zaten mevcut.");
        }

        label.Name = dto.Name.Trim();
        label.Color = dto.Color;
        _uow.Repository<Label>().Update(label);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<LabelDto>(label);
    }

    public async Task DeleteAsync(Guid userId, Guid labelId, CancellationToken ct = default)
    {
        var label = await _uow.Labels.GetByIdAsync(labelId, ct)
            ?? throw new EntityNotFoundException("Label", labelId);

        await _auth.EnsureCanManageProjectAsync(userId, label.ProjectId, ct);

        // TaskLabel kayıtları EF Core cascade (Cascade delete konfigürasyonu var) ile silinir
        _uow.Repository<Label>().Remove(label);
        await _uow.SaveChangesAsync(ct);
    }
}
