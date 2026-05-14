using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Workspace;

/// <summary>
/// Workspace controller integration testleri.
/// register-tenant ile default workspace oluşturulduğu için bu workspace üzerinde test yapılır.
/// </summary>
[Collection("Integration")]
public class WorkspaceControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkspaceControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, RegisterTenantResultDto Reg)> RegisterAndAuthAsync()
    {
        var client = CreateClient();
        var slug = "ws-test-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"owner-{Guid.NewGuid():N}@wstest.com";
        var reg = new RegisterTenantDto("WS Test Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.AccessToken);
        return (client, result);
    }

    // ─── Test 1: GET /api/workspaces — döner ve default workspace içerir ──

    [Fact]
    public async Task GetAll_AfterRegister_ReturnsDefaultWorkspace()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        var response = await client.GetAsync("/api/workspaces");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<WorkspaceDto>>();
        result.Should().NotBeNull();
        result!.Should().NotBeEmpty();
        result![0].MyRole.Should().Be("Owner");
    }

    // ─── Test 2: POST /api/workspaces — 201 ve doğru MyRole ───────────────

    [Fact]
    public async Task CreateWorkspace_ValidRequest_Returns201()
    {
        var (client, _) = await RegisterAndAuthAsync();
        var dto = new CreateWorkspaceDto("Engineering", "Eng team", "#7C3AED");

        var response = await client.PostAsJsonAsync("/api/workspaces", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<WorkspaceDto>();
        result!.Name.Should().Be("Engineering");
        result.MyRole.Should().Be("Admin");
        result.MemberCount.Should().Be(1);
    }

    // ─── Test 3: DELETE workspace without force — 422 ─────────────────────

    [Fact]
    public async Task DeleteWorkspace_WithActiveProjects_Returns422()
    {
        var (client, reg) = await RegisterAndAuthAsync();

        // default workspace'i bul (register-tenant default project ile gelir)
        var wsResponse = await client.GetAsync("/api/workspaces");
        var workspaces = await wsResponse.Content.ReadFromJsonAsync<List<WorkspaceDto>>();
        var wsId = workspaces![0].Id;

        // Silmeyi dene (içinde proje var)
        var response = await client.DeleteAsync($"/api/workspaces/{wsId}");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // ─── Test 4: DELETE workspace with force=true — 204 ───────────────────

    [Fact]
    public async Task DeleteWorkspace_ForceTrue_Returns204()
    {
        var (client, _) = await RegisterAndAuthAsync();

        // Önce yeni boş bir workspace oluştur
        var createResp = await client.PostAsJsonAsync("/api/workspaces",
            new CreateWorkspaceDto("Empty WS", null));
        var created = await createResp.Content.ReadFromJsonAsync<WorkspaceDto>();

        // Force=true ile sil (içinde proje yok)
        var response = await client.DeleteAsync($"/api/workspaces/{created!.Id}?force=true");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ─── Test 5: Tenant isolation — başka tenant'ın workspace'ine 404 ──────

    [Fact]
    public async Task GetWorkspace_OtherTenantWorkspace_Returns404()
    {
        // Tenant A
        var (clientA, _) = await RegisterAndAuthAsync();
        var wsA = (await (await clientA.GetAsync("/api/workspaces")).Content
            .ReadFromJsonAsync<List<WorkspaceDto>>())![0];

        // Tenant B — farklı token
        var (clientB, _) = await RegisterAndAuthAsync();

        // B ile A'nın workspace'ine eriş
        var response = await clientB.GetAsync($"/api/workspaces/{wsA.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
