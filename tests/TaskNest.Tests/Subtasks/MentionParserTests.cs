using FluentAssertions;
using TaskNest.Application.Common;

namespace TaskNest.Tests.Subtasks;

public class MentionParserTests
{
    // ─── ExtractMentions ──────────────────────────────────────────────────

    [Fact]
    public void ExtractMentions_PlainText_ReturnsEmpty()
    {
        var result = MentionParser.ExtractMentions("Normal bir yorum, mention yok.");
        result.Should().BeEmpty();
    }

    [Fact]
    public void ExtractMentions_SingleMention_ReturnsOne()
    {
        var result = MentionParser.ExtractMentions("Merhaba @ahmet bu işi yapabilir misin?");
        result.Should().ContainSingle().Which.Should().Be("ahmet");
    }

    [Fact]
    public void ExtractMentions_MultipleMentions_ReturnsAllUnique()
    {
        var result = MentionParser.ExtractMentions("@ahmet ve @ahmet tekrar ve @mehmet");
        result.Should().HaveCount(2);
        result.Should().Contain("ahmet");
        result.Should().Contain("mehmet");
    }

    [Fact]
    public void ExtractMentions_DotSeparatedUsername_ParsesCorrectly()
    {
        var result = MentionParser.ExtractMentions("@ada.lovelace bu konuyu inceleyebilir.");
        result.Should().ContainSingle().Which.Should().Be("ada.lovelace");
    }

    [Fact]
    public void ExtractMentions_AtEndOfSentence_Works()
    {
        var result = MentionParser.ExtractMentions("Lütfen bak @kaan");
        result.Should().ContainSingle().Which.Should().Be("kaan");
    }

    // ─── DeriveUsername ────────────────────────────────────────────────────

    [Fact]
    public void DeriveUsername_TurkishCharacters_Normalizes()
    {
        var result = MentionParser.DeriveUsername("Ahmet", "Yılmaz");
        result.Should().Be("ahmet.yilmaz");
    }

    [Fact]
    public void DeriveUsername_AllDiacritics_Removed()
    {
        // ş→s, ç→c, ğ→g, ı→i, ö→o, ü→u
        var result = MentionParser.DeriveUsername("Şevket", "Çağrı");
        result.Should().Be("sevket.cagri");
    }

    [Fact]
    public void DeriveUsername_LowerCase_Works()
    {
        var result = MentionParser.DeriveUsername("ADA", "LOVELACE");
        result.Should().Be("ada.lovelace");
    }
}
