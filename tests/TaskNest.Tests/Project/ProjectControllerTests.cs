using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Project;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Project;

[Collection("Integration")]
public class ProjectControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ProjectControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, RegisterTenantResultDto Reg, Guid WorkspaceId, Guid ProjectId)> SetupAsync()
    {
        var client = CreateClient();
        var slug = "proj-test-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"owner-{Guid.NewGuid():N}@projtest.com";
        var reg = new RegisterTenantDto("Proj Test Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        // default workspace'i al
        var ws = (await (await client.GetAsync("/api/workspaces")).Content
            .ReadFromJsonAsync<List<WorkspaceDto>>())![0];

        // default project (register-tenant ile oluştu)
        var projects = await (await client.GetAsync($"/api/projects?workspaceId={ws.Id}")).Content
            .ReadFromJsonAsync<List<ProjectDto>>();
        var projectId = projects![0].Id;

        return (client, result, ws.Id, projectId);
    }

    // ─── Test 1: POST /api/projects — 201 ─────────────────────────────────

    [Fact]
    public async Task CreateProject_ValidRequest_Returns201()
    {
        var (client, _, wsId, _) = await SetupAsync();
        var dto = new CreateProjectDto(wsId, "New Project", "A project", "#7C3AED");

        var response = await client.PostAsJsonAsync("/api/projects", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<ProjectDto>();
        result!.Name.Should().Be("New Project");
        result.MyRole.Should().Be("Admin");
        result.TaskCount.Should().Be(0);
    }

    // ─── Test 2: GET /api/projects/{id} — 200 ─────────────────────────────

    [Fact]
    public async Task GetProject_OwnProject_Returns200()
    {
        var (client, _, _, projectId) = await SetupAsync();

        var response = await client.GetAsync($"/api/projects/{projectId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ProjectDetailDto>();
        result.Should().NotBeNull();
        result!.Members.Should().NotBeEmpty();
    }

    // ─── Test 3: PUT /api/projects/{id} — status değişikliği ─────────────

    [Fact]
    public async Task UpdateProject_StatusChange_Returns200()
    {
        var (client, _, wsId, projectId) = await SetupAsync();

        var updateDto = new UpdateProjectDto("Updated Name", null, "#7C3AED", null, "OnHold", null, null);
        var response = await client.PutAsJsonAsync($"/api/projects/{projectId}", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ProjectDto>();
        result!.Status.Should().Be("OnHold");
        result.Name.Should().Be("Updated Name");
    }

    // ─── Test 4: Tenant isolation — başka tenant'ın projesine 404 ─────────

    [Fact]
    public async Task GetProject_OtherTenantProject_Returns404()
    {
        // Tenant A projesi
        var (_, _, _, projectIdA) = await SetupAsync();

        // Tenant B — farklı müşteri
        var clientB = CreateClient();
        var slugB = "proj-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Proj B", slugB, $"b-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var regResultB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regResultB!.AccessToken);

        // B ile A'nın projesine eriş
        var response = await clientB.GetAsync($"/api/projects/{projectIdA}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── Test 5: DELETE /api/projects/{id} — 204 (boş proje) ─────────────

    [Fact]
    public async Task DeleteProject_EmptyProject_Returns204()
    {
        var (client, _, wsId, _) = await SetupAsync();

        // Boş yeni proje oluştur
        var createResp = await client.PostAsJsonAsync("/api/projects",
            new CreateProjectDto(wsId, "Empty Project"));
        var created = await createResp.Content.ReadFromJsonAsync<ProjectDto>();

        // Sil (açık görev yok)
        var response = await client.DeleteAsync($"/api/projects/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ─── Test 6: Color validation — kırmızı → 400 ────────────────────────

    [Fact]
    public async Task CreateProject_InvalidColor_Returns400()
    {
        var (client, _, wsId, _) = await SetupAsync();

        // Hex olmayan color değeri
        var dto = new CreateProjectDto(wsId, "Bad Color Project", Color: "kırmızı");
        var response = await client.PostAsJsonAsync("/api/projects", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
