using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.TimeEntries;

[Collection("Integration")]
public class TimeEntryControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public TimeEntryControllerTests(CustomWebApplicationFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid TaskId)> SetupWithTaskAsync()
    {
        var client = CreateClient();
        var slug = "te-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("TE Co", slug, $"te-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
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
            new CreateTaskDto(full.Lists[0].Id, "Timer Task"))).Content.ReadFromJsonAsync<TaskDto>();

        return (client, task!.Id);
    }

    // ─── HAPPY: Start timer → 201 ────────────────────────────────────────

    [Fact]
    public async Task StartTimer_ValidTask_Returns201()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var response = await client.PostAsJsonAsync("/api/time-entries/start",
            new StartTimeEntryDto(taskId, "Working on this"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<TimeEntryDto>();
        result!.IsRunning.Should().BeTrue();
        result.EndedAt.Should().BeNull();
    }

    // ─── HAPPY: Stop timer → 200 ──────────────────────────────────────────

    [Fact]
    public async Task StopTimer_RunningEntry_Returns200WithDuration()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var startResp = await client.PostAsJsonAsync("/api/time-entries/start",
            new StartTimeEntryDto(taskId));
        var started = await startResp.Content.ReadFromJsonAsync<TimeEntryDto>();

        var response = await client.PostAsync($"/api/time-entries/{started!.Id}/stop", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TimeEntryDto>();
        result!.IsRunning.Should().BeFalse();
        result.EndedAt.Should().NotBeNull();
    }

    // ─── HAPPY: Get running timer ─────────────────────────────────────────

    [Fact]
    public async Task GetRunning_ActiveTimer_ReturnsEntry()
    {
        var (client, taskId) = await SetupWithTaskAsync();
        await client.PostAsJsonAsync("/api/time-entries/start", new StartTimeEntryDto(taskId));

        var response = await client.GetAsync("/api/time-entries/running");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TimeEntryDto>();
        result.Should().NotBeNull();
        result!.IsRunning.Should().BeTrue();
    }

    // ─── HAPPY: By-task with pagination ──────────────────────────────────

    [Fact]
    public async Task GetByTask_WithEntries_ReturnsSummary()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        // Start + stop bir entry
        var startResp = await client.PostAsJsonAsync("/api/time-entries/start",
            new StartTimeEntryDto(taskId));
        var started = await startResp.Content.ReadFromJsonAsync<TimeEntryDto>();
        await client.PostAsync($"/api/time-entries/{started!.Id}/stop", null);

        var response = await client.GetAsync($"/api/time-entries/by-task/{taskId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TimeEntrySummaryDto>();
        result!.TotalCount.Should().BeGreaterThanOrEqualTo(1);
    }

    // ─── NEGATIVE (auth): Cross-tenant task → 404 ────────────────────────

    [Fact]
    public async Task StartTimer_CrossTenantTask_Returns404()
    {
        var (_, taskIdA) = await SetupWithTaskAsync();

        // Tenant B
        var clientB = CreateClient();
        var regB = new RegisterTenantDto("TE B", "te-b-" + Guid.NewGuid().ToString("N")[..8],
            $"teb-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.PostAsJsonAsync("/api/time-entries/start",
            new StartTimeEntryDto(taskIdA));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
