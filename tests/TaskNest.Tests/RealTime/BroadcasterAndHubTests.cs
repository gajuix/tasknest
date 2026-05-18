using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Moq;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.RealTime;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.RealTime;

[Collection("Integration")]
public class BroadcasterAndHubTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public BroadcasterAndHubTests(CustomWebApplicationFactory factory) => _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(string AccessToken, Guid ListId, Guid BoardId)> SetupTenantAsync()
    {
        var client = CreateClient();
        var slug = "rt-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("RT Co", slug, $"rt-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        var ws = (await (await client.GetAsync("/api/workspaces")).Content.ReadFromJsonAsync<List<WorkspaceDto>>())![0];
        var projects = await (await client.GetAsync($"/api/projects?workspaceId={ws.Id}")).Content
            .ReadFromJsonAsync<List<Application.DTOs.Project.ProjectDto>>();
        var boards = await (await client.GetAsync($"/api/boards/by-project/{projects![0].Id}")).Content
            .ReadFromJsonAsync<List<BoardDto>>();
        var full = await (await client.GetAsync($"/api/boards/{boards![0].Id}/full")).Content
            .ReadFromJsonAsync<BoardFullDto>();

        return (result.AccessToken, full!.Lists[0].Id, boards[0].Id);
    }

    private HubConnection BuildConnection(string accessToken)
    {
        var server = _factory.Server;
        return new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/board", options =>
            {
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                options.AccessTokenProvider = () => System.Threading.Tasks.Task.FromResult<string?>(accessToken);
            })
            .Build();
    }

    // ─── HAPPY: Authenticated user can connect ────────────────────────────

    [Fact]
    public async Task BoardHub_AuthenticatedUser_CanConnect()
    {
        var (token, _, _) = await SetupTenantAsync();
        var conn = BuildConnection(token);

        await conn.StartAsync();

        conn.State.Should().Be(HubConnectionState.Connected);
        await conn.StopAsync();
    }

    // ─── NEGATIVE: Anonymous user cannot connect ──────────────────────────

    [Fact]
    public async Task BoardHub_AnonymousUser_CannotConnect()
    {
        var conn = new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/board", options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                // Access token yok
            })
            .Build();

        // 401 bekliyoruz — Hub [Authorize] attribute
        var act = async () => await conn.StartAsync();
        await act.Should().ThrowAsync<HttpRequestException>()
            .Where(e => e.Message.Contains("401") || e.StatusCode == HttpStatusCode.Unauthorized);
    }

    // ─── NEGATIVE: Non-member cannot join board ───────────────────────────

    [Fact]
    public async Task BoardHub_JoinBoard_NonMember_ThrowsHubException()
    {
        var (tokenA, _, boardIdA) = await SetupTenantAsync();

        // Tenant B — farklı kullanıcı
        var (tokenB, _, _) = await SetupTenantAsync();

        var connB = BuildConnection(tokenB);
        await connB.StartAsync();

        // B Tenant'ının kullanıcısı A Tenant'ının board'una katılmaya çalışıyor
        var act = async () => await connB.InvokeAsync("JoinBoard", boardIdA);

        // HubException veya başka bir exception (cross-tenant: board bulunamaz → access denied)
        await act.Should().ThrowAsync<Exception>();

        await connB.StopAsync();
    }

    // ─── HAPPY: Task move propagates via SignalR ──────────────────────────

    [Fact]
    public async Task TaskMove_PropagatesViaSignalR()
    {
        var (token, listId, boardId) = await SetupTenantAsync();
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Task oluştur
        var createResp = await client.PostAsJsonAsync("/api/tasks",
            new Application.DTOs.Task.CreateTaskDto(listId, "RealTime Task"));
        var task = await createResp.Content.ReadFromJsonAsync<TaskDto>();

        // SignalR connection aç ve board'a katıl
        var conn = BuildConnection(token);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinBoard", boardId);

        // TaskMoved event'ini yakala
        TaskNest.Application.RealTime.Events.TaskMovedEvent? received = null;
        conn.On<TaskNest.Application.RealTime.Events.TaskMovedEvent>("TaskMoved", ev => received = ev);

        // Target liste — board'un ikinci listesi
        var full = await (await client.GetAsync($"/api/boards/{boardId}/full")).Content
            .ReadFromJsonAsync<BoardFullDto>();
        var targetListId = full!.Lists[1].Id;

        // Taşı
        await client.PatchAsJsonAsync($"/api/tasks/{task!.Id}/move",
            new Application.DTOs.Task.MoveTaskDto(targetListId));

        // SignalR event'inin gelmesini bekle (max 3 saniye)
        await System.Threading.Tasks.Task.Delay(1000);

        received.Should().NotBeNull();
        received!.TaskId.Should().Be(task.Id);
        received.ToListId.Should().Be(targetListId);

        await conn.StopAsync();
    }
}
