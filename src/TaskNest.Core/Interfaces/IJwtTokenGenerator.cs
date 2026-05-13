using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

/// <summary>JWT access token ve refresh token üretimi. Implementation Infrastructure'dadır.</summary>
public interface IJwtTokenGenerator
{
    /// <summary>Kullanıcı claim'leri (sub, email, tenant_id, role, jti) ile imzalı JWT üretir.</summary>
    string GenerateAccessToken(User user);

    /// <summary>32-byte kriptografik rastgele token üretir, base64url encode eder.</summary>
    string GenerateRefreshToken();
}
