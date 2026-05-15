using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.List;

[Collection("Integration")]
public class ListControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ListControllerTests(CustomWebApplicationFactory factory) =>
        _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid BoardId)> SetupAsync()
    {
        var client = CreateClient();
        var slug = "lst-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"lst-{Guid.NewGuid():N}@test.com";
        var reg = new RegisterTenantDto("List Co", slug, email, "Strong123", "Ada", "Lo");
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
        return (client, boards![0].Id);
    }

    // ─── HAPPY: Create list ───────────────────────────────────────────────

    [Fact]
    public async Task CreateList_ValidRequest_Returns201()
    {
        var (client, boardId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/lists",
            new CreateListDto(boardId, "Review", "#7C3AED"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var list = await response.Content.ReadFromJsonAsync<ListDto>();
        list!.Name.Should().Be("Review");
        list.Position.Should().Be(400m); // 3 default lists (100/200/300) → 400
    }

    // ─── NEGATIVE: Empty name ─────────────────────────────────────────────

    [Fact]
    public async Task CreateList_EmptyName_Returns400()
    {
        var (client, boardId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/lists",
            new CreateListDto(boardId, "", "#94A3B8")); // Boş isim

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── NEGATIVE: Invalid color ──────────────────────────────────────────

    [Fact]
    public async Task CreateList_InvalidColor_Returns400()
    {
        var (client, boardId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/lists",
            new CreateListDto(boardId, "Test", "kırmızı")); // Hex değil

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── HAPPY: Reorder lists ─────────────────────────────────────────────

    [Fact]
    public async Task ReorderLists_ValidRequest_Returns204()
    {
        var (client, boardId) = await SetupAsync();

        // Board'un listlerini al
        var fullResp = await client.GetAsync($"/api/boards/{boardId}/full");
        var full = await fullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var listIds = full!.Lists.Select(l => l.Id).ToList();

        // Ters sıra
        listIds.Reverse();

        var response = await client.PostAsJsonAsync("/api/lists/reorder",
            new ReorderListsDto(boardId, listIds));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ─── NEGATIVE: Reorder with empty list IDs ───────────────────────────

    [Fact]
    public async Task ReorderLists_EmptyListIds_Returns400()
    {
        var (client, boardId) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/lists/reorder",
            new ReorderListsDto(boardId, Array.Empty<Guid>())); // Boş liste

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── HAPPY: Update list ───────────────────────────────────────────────

    [Fact]
    public async Task UpdateList_ValidRequest_Returns200()
    {
        var (client, boardId) = await SetupAsync();

        var fullResp = await client.GetAsync($"/api/boards/{boardId}/full");
        var full = await fullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var firstListId = full!.Lists[0].Id;

        var response = await client.PutAsJsonAsync($"/api/lists/{firstListId}",
            new UpdateListDto("Updated To Do", "#22C55E"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<ListDto>();
        list!.Name.Should().Be("Updated To Do");
    }
}
