using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.User;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.User;

[Collection("Integration")]
public class UserControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public UserControllerTests(CustomWebApplicationFactory factory) =>
        _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, RegisterTenantResultDto Reg)> RegisterAndAuthAsync(
        string suffix = "")
    {
        var client = CreateClient();
        var slug = "usr-" + Guid.NewGuid().ToString("N")[..8] + suffix;
        var email = $"usr-{Guid.NewGuid():N}@test.com";
        var reg = new RegisterTenantDto("User Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);
        return (client, result);
    }

    // ─── HAPPY: List users ─────────────────────────────────────────────────

    [Fact]
    public async Task GetAllUsers_ReturnsPagedList()
    {
        var (client, _) = await RegisterAndAuthAsync();

        var response = await client.GetAsync("/api/users?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>();
        result!.Items.Should().NotBeEmpty();
        result.TotalCount.Should().BeGreaterThan(0);
        result.Page.Should().Be(1);
    }

    // ─── HAPPY: List users with search ────────────────────────────────────

    [Fact]
    public async Task GetAllUsers_WithSearch_FiltersCorrectly()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        var response = await client.GetAsync($"/api/users?search={reg.User.Email}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<UserDto>>();
        result!.Items.Should().Contain(u => u.Email == reg.User.Email);
    }

    // ─── HAPPY: Invite user ────────────────────────────────────────────────

    [Fact]
    public async Task InviteUser_ValidRequest_Returns201WithRawToken()
    {
        var (client, _) = await RegisterAndAuthAsync();

        var dto = new InviteUserDto(
            $"invite-{Guid.NewGuid():N}@test.com",
            "Invited", "User", "Member");

        var response = await client.PostAsJsonAsync("/api/users/invite", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<InvitationCreatedDto>();
        result!.RawToken.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(dto.Email);
    }

    // ─── NEGATIVE: Invite with invalid email ──────────────────────────────

    [Fact]
    public async Task InviteUser_InvalidEmail_Returns400()
    {
        var (client, _) = await RegisterAndAuthAsync();

        var dto = new InviteUserDto("not-an-email", "Ada", "Lo", "Member");

        var response = await client.PostAsJsonAsync("/api/users/invite", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── NEGATIVE: Invite with Owner role → 400 ──────────────────────────

    [Fact]
    public async Task InviteUser_OwnerRole_Returns400()
    {
        var (client, _) = await RegisterAndAuthAsync();

        var dto = new InviteUserDto(
            $"owner-invite-{Guid.NewGuid():N}@test.com",
            "Ada", "Lo", "Owner"); // Owner davet ile atanamaz

        var response = await client.PostAsJsonAsync("/api/users/invite", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── NEGATIVE: Invite duplicate email → 409 ──────────────────────────

    [Fact]
    public async Task InviteUser_DuplicateEmail_Returns409()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        // Owner'ın kendi email'ini davet etmeye çalış
        var dto = new InviteUserDto(reg.User.Email, "Ada", "Lo", "Member");

        var response = await client.PostAsJsonAsync("/api/users/invite", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ─── NEGATIVE: Update last owner demote → 422 ─────────────────────────

    [Fact]
    public async Task UpdateUser_DemoteLastOwner_Returns422()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        // Owner'ı Member'a düşür
        var dto = new UpdateUserDto("Ada", "Lo", "Member", true);
        var response = await client.PutAsJsonAsync($"/api/users/{reg.User.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // ─── NEGATIVE: Delete other tenant's user → 404 (tenant isolation) ────

    [Fact]
    public async Task DeleteUser_OtherTenantUser_Returns404()
    {
        // Tenant A — owner of user A
        var (clientA, regA) = await RegisterAndAuthAsync("a");

        // Tenant B — create a separate user
        var (clientB, regB) = await RegisterAndAuthAsync("b");

        // Tenant A token ile Tenant B kullanıcısını silmeye çalış
        // Global query filter Tenant B user'ı filtreler → 404
        var response = await clientA.DeleteAsync($"/api/users/{regB.User.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── NEGATIVE: Update with short name → 400 ──────────────────────────

    [Fact]
    public async Task UpdateUser_ShortName_Returns400()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        var dto = new UpdateUserDto("A", "Lo", "Owner", true); // 1 char firstName

        var response = await client.PutAsJsonAsync($"/api/users/{reg.User.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
