using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Subtasks;

[Collection("Integration")]
public class SubtaskControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public SubtaskControllerTests(CustomWebApplicationFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid TaskId)> SetupWithTaskAsync()
    {
        var client = CreateClient();
        var slug = "sub-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("Sub Co", slug, $"sub-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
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
        var fullResp = await client.GetAsync($"/api/boards/{boards![0].Id}/full");
        var full = await fullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var listId = full!.Lists[0].Id;

        var taskResp = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Parent Task"));
        var task = await taskResp.Content.ReadFromJsonAsync<TaskDto>();
        return (client, task!.Id);
    }

    // ─── HAPPY: Create subtask → 201 ──────────────────────────────────────

    [Fact]
    public async Task CreateSubtask_ValidRequest_Returns201()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var response = await client.PostAsJsonAsync("/api/subtasks",
            new CreateSubtaskDto(taskId, "My Subtask"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<SubtaskDto>();
        result!.Title.Should().Be("My Subtask");
        result.Position.Should().Be(100m);
    }

    // ─── NEGATIVE (validation): Empty title → 400 ─────────────────────────

    [Fact]
    public async Task CreateSubtask_EmptyTitle_Returns400()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var response = await client.PostAsJsonAsync("/api/subtasks",
            new CreateSubtaskDto(taskId, ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── NEGATIVE (auth): Cross-tenant task → 404 ─────────────────────────

    [Fact]
    public async Task CreateSubtask_CrossTenantTask_Returns404()
    {
        var (_, taskIdA) = await SetupWithTaskAsync();

        var clientB = CreateClient();
        var slugB = "sub-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Sub B", slugB, $"sb-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.PostAsJsonAsync("/api/subtasks",
            new CreateSubtaskDto(taskIdA, "Hacked subtask"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
