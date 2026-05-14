using System.Security.Cryptography;
using System.Text;

namespace TaskNest.Application.Common;

/// <summary>Kullanıcı avatar URL'si hesaplamak için Gravatar yardımcı sınıfı.</summary>
public static class GravatarHelper
{
    public static string GetUrl(string email, int size = 200)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(normalized));
        var hash = Convert.ToHexString(bytes).ToLowerInvariant();
        return $"https://www.gravatar.com/avatar/{hash}?d=identicon&s={size}";
    }
}
