using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Label;

[Collection("Integration")]
public class LabelControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public LabelControllerTests(CustomWebApplicationFactory factory) =>
        _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid ProjectId)> SetupAsync()
    {
        var client = CreateClient();
        var slug = "lbl-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"lbl-{Guid.NewGuid():N}@test.com";
        var reg = new RegisterTenantDto("Label Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        var wsResp = await client.GetAsync("/api/workspaces");
        var ws = (await wsResp.Content.ReadFromJsonAsync<List<WorkspaceDto>>())![0];

        var projResp = await client.GetAsync($"/api/projects?workspaceId={ws.Id}");
        var projects = await projResp.Content.ReadFromJsonAsync<List<Application.DTOs.Project.ProjectDto>>();
        return (client, projects![0].Id);
    }

    // ─── HAPPY: Create label ──────────────────────────────────────────────

    [Fact]
    public async Task CreateLabel_ValidRequest_Returns201()
    {
        var (client, projectId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/labels",
            new CreateLabelDto(projectId, "Bug", "#EF4444"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var label = await response.Content.ReadFromJsonAsync<LabelDto>();
        label!.Name.Should().Be("Bug");
        label.Color.Should().Be("#EF4444");
    }

    // ─── NEGATIVE: Invalid color ──────────────────────────────────────────

    [Fact]
    public async Task CreateLabel_InvalidColor_Returns400()
    {
        var (client, projectId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/labels",
            new CreateLabelDto(projectId, "Bug", "kırmızı")); // Hex değil

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── NEGATIVE: Duplicate name → 409 ──────────────────────────────────

    [Fact]
    public async Task CreateLabel_DuplicateName_Returns409()
    {
        var (client, projectId) = await SetupAsync();

        await client.PostAsJsonAsync("/api/labels", new CreateLabelDto(projectId, "Bug", "#EF4444"));
        var response = await client.PostAsJsonAsync("/api/labels",
            new CreateLabelDto(projectId, "Bug", "#3B82F6")); // Aynı isim

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ─── HAPPY: Delete label ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteLabel_ValidRequest_Returns204()
    {
        var (client, projectId) = await SetupAsync();

        var createResp = await client.PostAsJsonAsync("/api/labels",
            new CreateLabelDto(projectId, "ToDelete", "#94A3B8"));
        var created = await createResp.Content.ReadFromJsonAsync<LabelDto>();

        var response = await client.DeleteAsync($"/api/labels/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
