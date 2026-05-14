using TaskNest.Core.Interfaces;

namespace TaskNest.Infrastructure.Security;

/// <summary>BCrypt work factor 11 — brute-force saldırılarına karşı yeterli gecikme sağlar.</summary>
public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password)
        => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash)
        => BCrypt.Net.BCrypt.Verify(password, hash);
}
