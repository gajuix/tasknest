using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.ActivityLog;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Activity;

[Collection("Integration")]
public class ActivityControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public ActivityControllerTests(CustomWebApplicationFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid ProjectId, Guid TaskId)> SetupWithTaskAsync()
    {
        var client = CreateClient();
        var slug = "act-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("Act Co", slug, $"act-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        var ws = (await (await client.GetAsync("/api/workspaces")).Content.ReadFromJsonAsync<List<WorkspaceDto>>())![0];
        var proj = (await (await client.GetAsync($"/api/projects?workspaceId={ws.Id}")).Content
            .ReadFromJsonAsync<List<Application.DTOs.Project.ProjectDto>>())![0];
        var boards = (await (await client.GetAsync($"/api/boards/by-project/{proj.Id}")).Content
            .ReadFromJsonAsync<List<BoardDto>>())![0];
        var full = (await (await client.GetAsync($"/api/boards/{boards.Id}/full")).Content
            .ReadFromJsonAsync<BoardFullDto>())!;
        var task = await (await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(full.Lists[0].Id, "Act Task"))).Content.ReadFromJsonAsync<TaskDto>();

        return (client, proj.Id, task!.Id);
    }

    // ─── HAPPY: GetByProject → 200 ────────────────────────────────────────

    [Fact]
    public async Task GetByProject_WithTaskCreated_Returns200WithItems()
    {
        var (client, projectId, _) = await SetupWithTaskAsync();

        var response = await client.GetAsync($"/api/activity/by-project/{projectId}?page=1&pageSize=20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<ActivityLogDto>>();
        result.Should().NotBeNull();
        result!.Items.Count.Should().BeGreaterThanOrEqualTo(1);
    }

    // ─── HAPPY: GetByUser → 200 ────────────────────────────────────────────

    [Fact]
    public async Task GetByUser_AfterActions_Returns200()
    {
        var (client, _, _) = await SetupWithTaskAsync();

        var response = await client.GetAsync("/api/activity/by-user?page=1&pageSize=20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<ActivityLogDto>>();
        result.Should().NotBeNull();
    }

    // ─── NEGATIVE (auth): Cross-tenant project → 403/404 ─────────────────

    [Fact]
    public async Task GetByProject_CrossTenant_Returns404()
    {
        var (_, projectIdA, _) = await SetupWithTaskAsync();

        // Tenant B
        var clientB = CreateClient();
        var regB = new RegisterTenantDto("Act B", "act-b-" + Guid.NewGuid().ToString("N")[..8],
            $"actb-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.GetAsync($"/api/activity/by-project/{projectIdA}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── NEGATIVE (auth): Unauthenticated → 401 ──────────────────────────

    [Fact]
    public async Task GetByProject_NoAuth_Returns401()
    {
        var client = CreateClient();
        var response = await client.GetAsync($"/api/activity/by-project/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ─── HAPPY: ActivityLog entity type matches action ────────────────────

    [Fact]
    public async Task GetByProject_TaskCreatedAction_HasCorrectEntityType()
    {
        var (client, projectId, _) = await SetupWithTaskAsync();

        var response = await client.GetAsync($"/api/activity/by-project/{projectId}");
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<ActivityLogDto>>();

        result!.Items.Should().Contain(l => l.EntityType == "Task");
    }
}
