using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Infrastructure.Data;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Auth;

/// <summary>
/// Integration testler — InMemory DB ile tam HTTP pipeline testi.
/// Her test metodunun kendi factory + DB instance'ı vardır (test izolasyonu).
/// </summary>
[Collection("Integration")]
public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    // ─── RegisterTenant ───────────────────────────────────────────────────

    [Fact]
    public async Task RegisterTenant_ValidRequest_Returns201WithTokens()
    {
        // Arrange
        var client = CreateClient();
        var dto = new RegisterTenantDto(
            "Integration Test Co", "int-test-" + Guid.NewGuid().ToString("N")[..8],
            $"owner-{Guid.NewGuid():N}@test.com", "Strong123", "Ada", "Lovelace");

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register-tenant", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.Tenant.Slug.Should().StartWith("int-test-");
        result.User.TenantRole.Should().Be("Owner");
    }

    [Fact]
    public async Task RegisterTenant_DuplicateSlug_Returns409()
    {
        // Arrange
        var client = CreateClient();
        var slug = "dup-slug-" + Guid.NewGuid().ToString("N")[..8];
        var dto1 = new RegisterTenantDto("Co1", slug, $"o1-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Bo");
        var dto2 = new RegisterTenantDto("Co2", slug, $"o2-{Guid.NewGuid():N}@t.com", "Strong123", "Carl", "Do");

        // Act
        await client.PostAsJsonAsync("/api/auth/register-tenant", dto1);
        var response = await client.PostAsJsonAsync("/api/auth/register-tenant", dto2);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ─── Login ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithTokens()
    {
        // Arrange
        var client = CreateClient();
        var email = $"login-{Guid.NewGuid():N}@test.com";
        var slug = "login-co-" + Guid.NewGuid().ToString("N")[..8];
        var regDto = new RegisterTenantDto("Login Co", slug, email, "Strong123", "Ada", "Lo");
        await client.PostAsJsonAsync("/api/auth/register-tenant", regDto);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "Strong123"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<AuthResultDto>();
        result!.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        // Arrange
        var client = CreateClient();
        var email = $"wrong-{Guid.NewGuid():N}@test.com";
        var slug = "wrong-co-" + Guid.NewGuid().ToString("N")[..8];
        var regDto = new RegisterTenantDto("Wrong Co", slug, email, "Strong123", "Ada", "Bo");
        await client.PostAsJsonAsync("/api/auth/register-tenant", regDto);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "WrongPassword1"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ─── Tenant Isolation ─────────────────────────────────────────────────

    [Fact]
    public async Task GetMe_WithTokenOfTenantA_CannotAccessTenantBData()
    {
        // Arrange
        var client = CreateClient();

        // Tenant A kullanıcısı kayıt ve giriş
        var emailA = $"ta-{Guid.NewGuid():N}@test.com";
        var slugA = "tenant-a-" + Guid.NewGuid().ToString("N")[..8];
        var regA = new RegisterTenantDto("Tenant A", slugA, emailA, "Strong123", "Ada", "User");
        var regResponse = await client.PostAsJsonAsync("/api/auth/register-tenant", regA);
        var regResult = await regResponse.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        var tokenA = regResult!.AccessToken;
        var tenantAId = regResult.Tenant.Id;

        // Tenant B kullanıcısı kayıt
        var emailB = $"tb-{Guid.NewGuid():N}@test.com";
        var slugB = "tenant-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Tenant B", slugB, emailB, "Strong123", "Bob", "User");
        var regResponseB = await client.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var regResultB = await regResponseB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        var tenantBUserId = regResultB!.User.Id;

        // Tenant A token'ı ile Tenant B kullanıcısına erişim denemesi
        // (GET /api/auth/me kendi bilgisini döner, ancak UserId Tenant B'ye ait değil)
        // Burada tenant izolasyonunu doğruluyoruz: Tenant A token ile /me çağrısı
        // Tenant A user bilgisi döndürmeli (B'ninki değil)
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenA);

        // Act
        var meResponse = await client.GetAsync("/api/auth/me");

        // Assert
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var meResult = await meResponse.Content.ReadFromJsonAsync<UserInfoDto>();

        // Tenant A token ile çağrıldığında Tenant A kullanıcısının bilgileri dönmeli
        meResult!.TenantId.Should().Be(tenantAId);
        // Tenant B kullanıcısının ID'sine eşit olmamalı
        meResult.Id.Should().NotBe(tenantBUserId);
    }
}
