using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.User;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
// Alias'lar: Application namespace'leriyle çakışan entity tipleri için
using ProjectEntity = TaskNest.Core.Entities.Project;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Application.Auth;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IPasswordHasher _hasher;
    private readonly IMapper _mapper;

    public AuthService(
        IUnitOfWork uow,
        IJwtTokenGenerator jwt,
        IPasswordHasher hasher,
        IMapper mapper)
    {
        _uow = uow;
        _jwt = jwt;
        _hasher = hasher;
        _mapper = mapper;
    }

    /// <summary>
    /// Tek transaction'da: Tenant + User(Owner) + Workspace + Project + Board + 3 List + 3 Task oluşturur.
    /// Onboarding sample data ile kullanıcı direkt kanban board'u görür.
    /// </summary>
    public async Task<RegisterTenantResultDto> RegisterTenantAsync(RegisterTenantDto dto, CancellationToken ct = default)
    {
        // Slug uniqueness
        var existingTenant = await _uow.Tenants.GetBySlugAsync(dto.Slug.ToLower().Trim(), ct);
        if (existingTenant is not null)
            throw new ConflictException("DUPLICATE_SLUG", $"'{dto.Slug}' slug'ı zaten kullanılıyor.");

        // Email global uniqueness
        var existingUser = await _uow.Users.GetByEmailAsync(dto.OwnerEmail, ct);
        if (existingUser is not null)
            throw new ConflictException("DUPLICATE_EMAIL", $"'{dto.OwnerEmail}' e-posta adresi zaten kayıtlı.");

        await _uow.BeginTransactionAsync(ct);
        try
        {
            // 1. Tenant
            var tenant = new Tenant
            {
                CompanyName = dto.CompanyName.Trim(),
                Slug = dto.Slug.ToLower().Trim(),
            };
            await _uow.Repository<Tenant>().AddAsync(tenant, ct);

            // 2. Owner user
            var owner = new User
            {
                TenantId = tenant.Id,
                Email = dto.OwnerEmail.ToLower().Trim(),
                PasswordHash = _hasher.Hash(dto.OwnerPassword),
                FirstName = dto.OwnerFirstName.Trim(),
                LastName = dto.OwnerLastName.Trim(),
                TenantRole = TenantRoles.Owner,
            };
            await _uow.Repository<User>().AddAsync(owner, ct);

            // 3. Default workspace
            var workspace = new WorkspaceEntity
            {
                TenantId = tenant.Id,
                Name = dto.CompanyName.Trim(),
                CreatedByUserId = owner.Id,
            };
            await _uow.Repository<WorkspaceEntity>().AddAsync(workspace, ct);

            // Owner → workspace Admin üyeliği
            var wsMember = new WorkspaceMember
            {
                TenantId = tenant.Id,
                WorkspaceId = workspace.Id,
                UserId = owner.Id,
                Role = MembershipRoles.Admin,
            };
            await _uow.Repository<WorkspaceMember>().AddAsync(wsMember, ct);

            // 4. Default project
            var project = new ProjectEntity
            {
                TenantId = tenant.Id,
                WorkspaceId = workspace.Id,
                Name = "Welcome to TaskNest",
                CreatedByUserId = owner.Id,
            };
            await _uow.Repository<ProjectEntity>().AddAsync(project, ct);

            // Owner → project Admin üyeliği
            var pmMember = new ProjectMember
            {
                TenantId = tenant.Id,
                ProjectId = project.Id,
                UserId = owner.Id,
                Role = MembershipRoles.Admin,
            };
            await _uow.Repository<ProjectMember>().AddAsync(pmMember, ct);

            // 5. Default board
            var board = new Board
            {
                TenantId = tenant.Id,
                ProjectId = project.Id,
                Name = "My First Board",
                Position = 100m,
                CreatedByUserId = owner.Id,
            };
            await _uow.Repository<Board>().AddAsync(board, ct);

            // 6. 3 default list
            var listToDo = new TaskNest.Core.Entities.List
            {
                TenantId = tenant.Id,
                BoardId = board.Id,
                Name = "To Do",
                Color = "#94A3B8",
                Position = 100m,
            };
            var listInProgress = new TaskNest.Core.Entities.List
            {
                TenantId = tenant.Id,
                BoardId = board.Id,
                Name = "In Progress",
                Color = "#3B82F6",
                Position = 200m,
            };
            var listDone = new TaskNest.Core.Entities.List
            {
                TenantId = tenant.Id,
                BoardId = board.Id,
                Name = "Done",
                Color = "#22C55E",
                Position = 300m,
            };
            await _uow.Repository<TaskNest.Core.Entities.List>().AddAsync(listToDo, ct);
            await _uow.Repository<TaskNest.Core.Entities.List>().AddAsync(listInProgress, ct);
            await _uow.Repository<TaskNest.Core.Entities.List>().AddAsync(listDone, ct);

            // 7. 3 sample tasks (onboarding)
            var tasks = new[]
            {
                new TaskItem
                {
                    TenantId = tenant.Id,
                    ListId = listToDo.Id,
                    ProjectId = project.Id,
                    Title = "👋 Welcome to TaskNest! Explore your board",
                    Position = 100m,
                    CreatedByUserId = owner.Id,
                    ExternalUuid = Guid.NewGuid().ToString(),
                },
                new TaskItem
                {
                    TenantId = tenant.Id,
                    ListId = listInProgress.Id,
                    ProjectId = project.Id,
                    Title = "🚀 Create your first project and invite your team",
                    Position = 100m,
                    CreatedByUserId = owner.Id,
                    ExternalUuid = Guid.NewGuid().ToString(),
                },
                new TaskItem
                {
                    TenantId = tenant.Id,
                    ListId = listDone.Id,
                    ProjectId = project.Id,
                    Title = "✅ Sign up for TaskNest",
                    Position = 100m,
                    IsCompleted = true,
                    CompletedAt = DateTime.UtcNow,
                    CreatedByUserId = owner.Id,
                    ExternalUuid = Guid.NewGuid().ToString(),
                },
            };
            foreach (var task in tasks)
                await _uow.Repository<TaskItem>().AddAsync(task, ct);

            await _uow.SaveChangesAsync(ct);
            await _uow.CommitAsync(ct);

            // Token üretimi (transaction dışında; commit başarılıysa devam et)
            owner.Tenant = tenant;
            var (accessToken, refreshToken) = await GenerateAndSaveTokensAsync(owner, tenant.Id, ct);

            return new RegisterTenantResultDto(
                _mapper.Map<TenantDto>(tenant),
                _mapper.Map<UserInfoDto>(owner),
                accessToken,
                refreshToken);
        }
        catch
        {
            await _uow.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        var user = await _uow.Users.GetByEmailWithTenantAsync(dto.Email, ct);

        // Credential doğrulaması — detaylı hata vermiyoruz (security)
        if (user is null || !_hasher.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedException("INVALID_CREDENTIALS", "E-posta veya parola hatalı.");

        if (!user.IsActive)
            throw new ForbiddenException("ACCOUNT_INACTIVE", "Hesabınız devre dışı bırakılmış.");

        user.LastLoginAt = DateTime.UtcNow;
        _uow.Users.Update(user);

        var (accessToken, refreshToken) = await GenerateAndSaveTokensAsync(user, user.TenantId, ct);
        await _uow.SaveChangesAsync(ct);

        return new AuthResultDto(_mapper.Map<UserInfoDto>(user), accessToken, refreshToken);
    }

    public async Task<AuthResultDto> RefreshTokenAsync(RefreshTokenDto dto, CancellationToken ct = default)
    {
        var hash = HashToken(dto.RefreshToken);
        var stored = await _uow.Repository<RefreshToken>()
            .FirstOrDefaultAsync(rt => rt.TokenHash == hash && rt.RevokedAt == null, ct);

        if (stored is null || stored.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedException("INVALID_REFRESH_TOKEN", "Yenileme token'ı geçersiz veya süresi dolmuş.");

        var user = await _uow.Users.GetByIdAsync(stored.UserId, ct)
            ?? throw new UnauthorizedException("INVALID_REFRESH_TOKEN", "Kullanıcı bulunamadı.");

        // Mevcut token'ı iptal et
        stored.RevokedAt = DateTime.UtcNow;
        stored.RevocationReason = "Rotated";
        _uow.Repository<RefreshToken>().Update(stored);

        var (accessToken, newRefreshToken) = await GenerateAndSaveTokensAsync(user, user.TenantId, ct);
        stored.ReplacedByTokenHash = HashToken(newRefreshToken);
        await _uow.SaveChangesAsync(ct);

        // Tenant bilgisi UserInfoDto için gerekli
        var tenant = await _uow.Tenants.GetByIdAsync(user.TenantId, ct);
        user.Tenant = tenant!;

        return new AuthResultDto(_mapper.Map<UserInfoDto>(user), accessToken, newRefreshToken);
    }

    public async Task LogoutAsync(Guid userId, CancellationToken ct = default)
    {
        var tokens = await _uow.Repository<RefreshToken>()
            .FindAsync(rt => rt.UserId == userId && rt.RevokedAt == null, ct);

        var now = DateTime.UtcNow;
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.RevocationReason = "Logout";
            _uow.Repository<RefreshToken>().Update(token);
        }

        await _uow.SaveChangesAsync(ct);
    }

    public async Task<UserInfoDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _uow.Repository<User>()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
            throw new EntityNotFoundException("User", userId);

        var tenant = await _uow.Tenants.GetByIdAsync(user.TenantId, ct);
        if (tenant is not null)
            user.Tenant = tenant;

        return _mapper.Map<UserInfoDto>(user);
    }

    public async Task<InvitationDetailsDto> GetInvitationDetailsAsync(string token, CancellationToken ct = default)
    {
        var hash = HashToken(token);
        var invitation = await _uow.Repository<InvitationToken>()
            .FirstOrDefaultAsync(i => i.TokenHash == hash, ct);

        if (invitation is null)
            throw new EntityNotFoundException("INVITATION_NOT_FOUND", "Davet bulunamadı.");

        if (invitation.IsUsed)
            throw new BusinessRuleException("INVITATION_USED", "Bu davet bağlantısı daha önce kullanılmış.");

        if (invitation.ExpiresAt < DateTime.UtcNow)
            throw new BusinessRuleException("INVITATION_EXPIRED", "Davet bağlantısının süresi dolmuş.");

        var tenant = await _uow.Tenants.GetByIdAsync(invitation.TenantId, ct);

        return new InvitationDetailsDto(
            invitation.Email,
            invitation.FirstName,
            invitation.LastName,
            invitation.TenantRole,
            tenant?.CompanyName ?? string.Empty,
            invitation.ExpiresAt);
    }

    public async Task<AuthResultDto> AcceptInvitationAsync(AcceptInvitationDto dto, CancellationToken ct = default)
    {
        var hash = HashToken(dto.Token);
        var invitation = await _uow.Repository<InvitationToken>()
            .FirstOrDefaultAsync(i => i.TokenHash == hash, ct);

        if (invitation is null)
            throw new EntityNotFoundException("INVITATION_NOT_FOUND", "Davet bulunamadı.");

        if (invitation.IsUsed)
            throw new BusinessRuleException("INVITATION_USED", "Bu davet bağlantısı daha önce kullanılmış.");

        if (invitation.ExpiresAt < DateTime.UtcNow)
            throw new BusinessRuleException("INVITATION_EXPIRED", "Davet bağlantısının süresi dolmuş.");

        // Email zaten kayıtlı mı?
        var existing = await _uow.Users.GetByEmailAsync(invitation.Email, ct);
        if (existing is not null)
            throw new ConflictException("DUPLICATE_EMAIL", "Bu e-posta ile zaten bir hesap mevcut.");

        await _uow.BeginTransactionAsync(ct);
        try
        {
            var user = new User
            {
                TenantId = invitation.TenantId,
                Email = invitation.Email,
                PasswordHash = _hasher.Hash(dto.Password),
                FirstName = invitation.FirstName,
                LastName = invitation.LastName,
                TenantRole = invitation.TenantRole,
            };
            await _uow.Repository<User>().AddAsync(user, ct);

            invitation.IsUsed = true;
            invitation.UsedAt = DateTime.UtcNow;
            _uow.Repository<InvitationToken>().Update(invitation);

            await _uow.SaveChangesAsync(ct);
            await _uow.CommitAsync(ct);

            var tenant = await _uow.Tenants.GetByIdAsync(invitation.TenantId, ct);
            user.Tenant = tenant!;

            var (accessToken, refreshToken) = await GenerateAndSaveTokensAsync(user, invitation.TenantId, ct);
            await _uow.SaveChangesAsync(ct);

            return new AuthResultDto(_mapper.Map<UserInfoDto>(user), accessToken, refreshToken);
        }
        catch
        {
            await _uow.RollbackAsync(ct);
            throw;
        }
    }

    // --- Yardımcı metodlar ---

    private async Task<(string AccessToken, string RefreshToken)> GenerateAndSaveTokensAsync(
        User user, Guid tenantId, CancellationToken ct)
    {
        var accessToken = _jwt.GenerateAccessToken(user);
        var rawRefreshToken = _jwt.GenerateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            TenantId = tenantId,
            UserId = user.Id,
            TokenHash = HashToken(rawRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(14),
        };
        await _uow.Repository<RefreshToken>().AddAsync(refreshTokenEntity, ct);

        return (accessToken, rawRefreshToken);
    }

    // ─── Davet oluşturma / resend / iptal ─────────────────────────────────

    /// <summary>
    /// Yeni davet token'ı oluşturur.
    /// Raw token response'a konur (MVP dev mode). Phase 3'te email ile gönderilir.
    /// </summary>
    public async Task<InvitationCreatedDto> CreateInvitationAsync(
        InviteUserDto dto, Guid invitedByUserId, CancellationToken ct = default)
    {
        // Email globally unique mi?
        var existingUser = await _uow.Users.GetByEmailAsync(dto.Email, ct);
        if (existingUser is not null)
            throw new ConflictException("USER_ALREADY_EXISTS",
                $"'{dto.Email}' e-posta adresi zaten kayıtlı.");

        var invitedBy = await _uow.Repository<UserEntity>()
            .FirstOrDefaultAsync(u => u.Id == invitedByUserId, ct)
            ?? throw new EntityNotFoundException("User", invitedByUserId);

        // Aynı tenant + email için aktif davet var mı?
        var existing = await _uow.Invitations
            .GetActiveByEmailAndTenantAsync(dto.Email, invitedBy.TenantId, ct);
        if (existing is not null)
            throw new ConflictException("ACTIVE_INVITATION_EXISTS",
                "Bu e-posta için zaten aktif bir davet mevcut.");

        var rawToken = _jwt.GenerateRefreshToken();
        var tokenHash = HashToken(rawToken);

        var invitation = new InvitationToken
        {
            TenantId = invitedBy.TenantId,
            InvitedByUserId = invitedByUserId,
            TokenHash = tokenHash,
            Email = dto.Email.ToLower().Trim(),
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            TenantRole = dto.TenantRole,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
        };
        await _uow.Repository<InvitationToken>().AddAsync(invitation, ct);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3: email gönder (invitation link ile)
        return new InvitationCreatedDto(invitation.Id, dto.Email, invitation.ExpiresAt, rawToken);
    }

    /// <summary>
    /// Eski daveti iptal edip yeni token üretir.
    /// Raw token response'a konur (MVP dev mode).
    /// </summary>
    public async Task<InvitationCreatedDto> ResendInvitationAsync(
        Guid invitationId, CancellationToken ct = default)
    {
        var old = await _uow.Repository<InvitationToken>()
            .FirstOrDefaultAsync(i => i.Id == invitationId, ct)
            ?? throw new EntityNotFoundException("Invitation", invitationId);

        if (old.IsUsed)
            throw new BusinessRuleException("INVITATION_USED",
                "Bu davet zaten kullanılmış, yeniden gönderilemez.");

        // Eski token'ı geçersiz kıl
        old.IsUsed = true;
        old.UsedAt = DateTime.UtcNow;
        _uow.Repository<InvitationToken>().Update(old);

        // Yeni token
        var rawToken = _jwt.GenerateRefreshToken();
        var newInvitation = new InvitationToken
        {
            TenantId = old.TenantId,
            InvitedByUserId = old.InvitedByUserId,
            TokenHash = HashToken(rawToken),
            Email = old.Email,
            FirstName = old.FirstName,
            LastName = old.LastName,
            TenantRole = old.TenantRole,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
        };
        await _uow.Repository<InvitationToken>().AddAsync(newInvitation, ct);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3: email gönder
        return new InvitationCreatedDto(newInvitation.Id, newInvitation.Email, newInvitation.ExpiresAt, rawToken);
    }

    /// <summary>Bekleyen daveti iptal eder (soft-delete).</summary>
    public async Task CancelInvitationAsync(Guid invitationId, CancellationToken ct = default)
    {
        var invitation = await _uow.Repository<InvitationToken>()
            .FirstOrDefaultAsync(i => i.Id == invitationId, ct)
            ?? throw new EntityNotFoundException("Invitation", invitationId);

        if (invitation.IsUsed)
            throw new BusinessRuleException("INVITATION_USED",
                "Kullanılmış davetler iptal edilemez.");

        _uow.Repository<InvitationToken>().Remove(invitation); // soft-delete
        await _uow.SaveChangesAsync(ct);
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
