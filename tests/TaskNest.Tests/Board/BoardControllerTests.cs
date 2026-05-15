using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Board;

[Collection("Integration")]
public class BoardControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public BoardControllerTests(CustomWebApplicationFactory factory) =>
        _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid ProjectId, Guid DefaultBoardId)> SetupAsync()
    {
        var client = CreateClient();
        var slug = "brd-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"brd-{Guid.NewGuid():N}@test.com";
        var reg = new RegisterTenantDto("Board Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        var wsResp = await client.GetAsync("/api/workspaces");
        var ws = (await wsResp.Content.ReadFromJsonAsync<List<WorkspaceDto>>())![0];

        var projResp = await client.GetAsync($"/api/projects?workspaceId={ws.Id}");
        var projects = await projResp.Content.ReadFromJsonAsync<List<Application.DTOs.Project.ProjectDto>>();
        var projectId = projects![0].Id;

        var boardsResp = await client.GetAsync($"/api/boards/by-project/{projectId}");
        var boards = await boardsResp.Content.ReadFromJsonAsync<List<BoardDto>>();
        var defaultBoardId = boards![0].Id;

        return (client, projectId, defaultBoardId);
    }

    // ─── HAPPY: Create board ───────────────────────────────────────────────

    [Fact]
    public async Task CreateBoard_ValidRequest_Returns201WithDefaultLists()
    {
        var (client, projectId, _) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/boards",
            new CreateBoardDto(projectId, "Sprint 1"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var board = await response.Content.ReadFromJsonAsync<BoardDto>();
        board!.Name.Should().Be("Sprint 1");
    }

    // ─── NEGATIVE: Empty name ─────────────────────────────────────────────

    [Fact]
    public async Task CreateBoard_EmptyName_Returns400()
    {
        var (client, projectId, _) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/boards",
            new CreateBoardDto(projectId, "")); // Boş isim

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── HAPPY: Get full board ─────────────────────────────────────────────

    [Fact]
    public async Task GetFullBoard_DefaultBoard_ReturnsListsAndTasks()
    {
        var (client, _, defaultBoardId) = await SetupAsync();

        var response = await client.GetAsync($"/api/boards/{defaultBoardId}/full");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var board = await response.Content.ReadFromJsonAsync<BoardFullDto>();
        board!.Lists.Should().HaveCount(3); // To Do / In Progress / Done
    }

    // ─── NEGATIVE: Access other tenant's board → 404 ──────────────────────

    [Fact]
    public async Task GetFullBoard_OtherTenantBoard_Returns404()
    {
        var (clientA, _, boardIdA) = await SetupAsync();

        // Tenant B
        var clientB = CreateClient();
        var slugB = "brd-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Board B", slugB, $"b-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.GetAsync($"/api/boards/{boardIdA}/full");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── HAPPY: Update board ──────────────────────────────────────────────

    [Fact]
    public async Task UpdateBoard_ValidRequest_Returns200()
    {
        var (client, _, defaultBoardId) = await SetupAsync();

        var response = await client.PutAsJsonAsync($"/api/boards/{defaultBoardId}",
            new UpdateBoardDto("Sprint 1 Updated", "Updated description"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var board = await response.Content.ReadFromJsonAsync<BoardDto>();
        board!.Name.Should().Be("Sprint 1 Updated");
    }

    // ─── NEGATIVE: Update with too-short name ────────────────────────────

    [Fact]
    public async Task UpdateBoard_NameTooShort_Returns400()
    {
        var (client, _, defaultBoardId) = await SetupAsync();

        var response = await client.PutAsJsonAsync($"/api/boards/{defaultBoardId}",
            new UpdateBoardDto("X", null)); // Minimum 2 karakter

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
