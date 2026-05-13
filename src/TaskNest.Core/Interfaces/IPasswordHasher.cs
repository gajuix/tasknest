namespace TaskNest.Core.Interfaces;

/// <summary>Parola hash ve doğrulama. Implementation BCrypt work factor 11 kullanır.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
