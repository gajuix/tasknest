using System.Text.RegularExpressions;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.Common;

/// <summary>
/// Yorum metnindeki @mention'ları çıkarır ve proje üyelerine çözümler.
/// Spec regex (AI_INSTRUCTIONS kritik not): @([a-z0-9]+\.[a-z0-9]+)|@([a-z0-9]+)
/// Türkçe karakter normalizasyonu: ş→s, ç→c, ğ→g, ı→i, ö→o, ü→u
/// </summary>
public static class MentionParser
{
    // Spec'ten: @firstname.lastname veya @username
    private static readonly Regex MentionRegex = new(
        @"@([a-z0-9]+(?:\.[a-z0-9]+)*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Metin içindeki @mention'ları çıkarır.
    /// Küçük harf normalize edilmiş, en az 2 karakter, unique listesi döner.
    /// </summary>
    public static IReadOnlyList<string> ExtractMentions(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        return MentionRegex.Matches(text)
            .Select(m => m.Groups[1].Value.ToLowerInvariant())
            .Where(m => m.Length >= 2)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Kullanıcı adından mention username'i türetir.
    /// "Ahmet Yılmaz" → "ahmet.yilmaz"
    /// Türkçe karakterler normalize edilir.
    /// </summary>
    public static string DeriveUsername(string firstName, string lastName)
    {
        var fn = NormalizeTurkish(firstName.Trim().ToLowerInvariant());
        var ln = NormalizeTurkish(lastName.Trim().ToLowerInvariant());
        return $"{fn}.{ln}";
    }

    /// <summary>
    /// E-posta prefix'inden fallback username üretir.
    /// "ahmet.yilmaz@example.com" → "ahmet.yilmaz"
    /// </summary>
    public static string DeriveUsernameFromEmail(string email)
    {
        var prefix = email.Split('@')[0].ToLowerInvariant();
        return NormalizeTurkish(prefix);
    }

    /// <summary>
    /// Mention metinlerini proje üyeleri arasında kullanıcılara çözümler.
    /// Caller, kendi mention'ını filtrelemekten sorumludur.
    /// </summary>
    public static async Task<IReadOnlyList<User>> ResolveMentionsAsync(
        IReadOnlyList<string> mentions,
        Guid projectId,
        IProjectRepository projectRepo,
        CancellationToken ct)
    {
        if (!mentions.Any()) return Array.Empty<User>();

        var members = await projectRepo.GetMembersAsync(projectId, ct);
        var result = new List<User>();

        foreach (var member in members.Where(m => m.User != null))
        {
            var user = member.User!;
            var derivedUsername = DeriveUsername(user.FirstName, user.LastName);
            var emailUsername = DeriveUsernameFromEmail(user.Email);

            if (mentions.Contains(derivedUsername) || mentions.Contains(emailUsername))
                result.Add(user);
        }

        return result.DistinctBy(u => u.Id).ToList();
    }

    // ─── Yardımcı ─────────────────────────────────────────────────────────

    private static string NormalizeTurkish(string text) =>
        text
            .Replace("ş", "s").Replace("Ş", "s")
            .Replace("ç", "c").Replace("Ç", "c")
            .Replace("ğ", "g").Replace("Ğ", "g")
            .Replace("ı", "i").Replace("İ", "i")
            .Replace("ö", "o").Replace("Ö", "o")
            .Replace("ü", "u").Replace("Ü", "u");
}
