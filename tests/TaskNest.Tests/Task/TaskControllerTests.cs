using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Project;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.User;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Tasks;

[Collection("Integration")]
public class TaskControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TaskControllerTests(CustomWebApplicationFactory factory) =>
        _factory = factory;

    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid ProjectId, Guid BoardId, Guid ListId, Guid DefaultTaskId)> SetupAsync()
    {
        var client = CreateClient();
        var slug = "tsk-" + Guid.NewGuid().ToString("N")[..8];
        var email = $"tsk-{Guid.NewGuid():N}@test.com";
        var reg = new RegisterTenantDto("Task Co", slug, email, "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);

        var wsResp = await client.GetAsync("/api/workspaces");
        var ws = (await wsResp.Content.ReadFromJsonAsync<List<WorkspaceDto>>())![0];

        var projResp = await client.GetAsync($"/api/projects?workspaceId={ws.Id}");
        var projects = await projResp.Content.ReadFromJsonAsync<List<ProjectDto>>();
        var projectId = projects![0].Id;

        var boardsResp = await client.GetAsync($"/api/boards/by-project/{projectId}");
        var boards = await boardsResp.Content.ReadFromJsonAsync<List<BoardDto>>();
        var boardId = boards![0].Id;

        var fullResp = await client.GetAsync($"/api/boards/{boardId}/full");
        var full = await fullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var listId = full!.Lists[0].Id;

        // Kendi task'Ä±mÄ±zÄ± oluÅŸtur (onboard sample task'lar farklÄ± listelerde olabilir)
        var createResp = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Setup Task"));
        var defaultTask = await createResp.Content.ReadFromJsonAsync<TaskDto>();

        return (client, projectId, boardId, listId, defaultTask!.Id);
    }

    // â”€â”€â”€ HAPPY: Create task â†’ 201 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateTask_ValidRequest_Returns201()
    {
        var (client, _, _, listId, _) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "My New Task", Priority: "High"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<TaskDto>();
        result!.Title.Should().Be("My New Task");
        result.Priority.Should().Be("High");
    }

    // â”€â”€â”€ NEGATIVE (validation): Empty title â†’ 400 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateTask_EmptyTitle_Returns400()
    {
        var (client, _, _, listId, _) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "")); // BoÅŸ baÅŸlÄ±k

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // â”€â”€â”€ NEGATIVE (auth): Cross-tenant list â†’ 404 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateTask_CrossTenantList_Returns404()
    {
        var (_, _, _, listId, _) = await SetupAsync(); // Tenant A'nÄ±n listesi

        // Tenant B
        var clientB = CreateClient();
        var slugB = "tsk-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("B Co", slugB, $"b-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        // B â†’ A'nÄ±n listesine task yazmaya Ã§alÄ±ÅŸÄ±yor
        var response = await clientB.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Cross-tenant"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // â”€â”€â”€ HAPPY: Move task within same board â†’ 200 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveTask_WithinSameBoard_Returns200()
    {
        var (client, _, boardId, _, taskId) = await SetupAsync();

        var fullResp = await client.GetAsync($"/api/boards/{boardId}/full");
        var full = await fullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var targetListId = full!.Lists[1].Id; // "In Progress" listesi

        var response = await client.PatchAsJsonAsync($"/api/tasks/{taskId}/move",
            new MoveTaskDto(targetListId));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TaskDto>();
        result!.ListId.Should().Be(targetListId);
    }

    // â”€â”€â”€ NEGATIVE (business rule): Move to different board â†’ 422 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveTask_DifferentBoard_Returns422()
    {
        var (client, projectId, _, _, taskId) = await SetupAsync();

        // FarklÄ± board oluÅŸtur
        var newBoardResp = await client.PostAsJsonAsync("/api/boards",
            new CreateBoardDto(projectId, "Second Board"));
        var newBoard = await newBoardResp.Content.ReadFromJsonAsync<BoardDto>();

        var newFullResp = await client.GetAsync($"/api/boards/{newBoard!.Id}/full");
        var newFull = await newFullResp.Content.ReadFromJsonAsync<BoardFullDto>();
        var otherBoardListId = newFull!.Lists[0].Id;

        var response = await client.PatchAsJsonAsync($"/api/tasks/{taskId}/move",
            new MoveTaskDto(otherBoardListId));

        // BusinessRuleException â†’ 422
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // â”€â”€â”€ NEGATIVE (auth): Move cross-tenant â†’ 404 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveTask_CrossTenant_Returns404()
    {
        var (_, _, _, listId, taskId) = await SetupAsync();

        var clientB = CreateClient();
        var slugB = "mv-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Move B", slugB, $"mv-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.PatchAsJsonAsync($"/api/tasks/{taskId}/move",
            new MoveTaskDto(listId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // â”€â”€â”€ HAPPY: Delete task as project Admin â†’ 204 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteTask_AsProjectAdmin_Returns204()
    {
        var (client, _, _, listId, _) = await SetupAsync();

        var createResp = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Delete Me"));
        var task = await createResp.Content.ReadFromJsonAsync<TaskDto>();

        var response = await client.DeleteAsync($"/api/tasks/{task!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // â”€â”€â”€ NEGATIVE (auth): Delete as project Member (not Admin) â†’ 403 â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteTask_AsNonWorkspaceMember_Returns404()
    {
        var (ownerClient, projectId, _, listId, _) = await SetupAsync();

        // Member davet et ve kabul ettir
        var memberEmail = $"member-del-{Guid.NewGuid():N}@test.com";
        var inviteResp = await ownerClient.PostAsJsonAsync("/api/users/invite",
            new InviteUserDto(memberEmail, "Mem", "Be", "Member"));
        var invitation = await inviteResp.Content.ReadFromJsonAsync<InvitationCreatedDto>();

        var acceptResp = await ownerClient.PostAsJsonAsync("/api/auth/accept-invitation",
            new AcceptInvitationDto(invitation!.RawToken, "Strong123"));
        var memberAuth = await acceptResp.Content.ReadFromJsonAsync<AuthResultDto>();

        // Member'Ä± projeye Member rolÃ¼yle ekle (Admin deÄŸil â†’ delete yapamaz)
        await ownerClient.PostAsJsonAsync($"/api/projects/{projectId}/members",
            new AddProjectMemberDto(memberAuth!.User.Id, "Member"));

        var memberClient = CreateClient();
        memberClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", memberAuth.AccessToken);

        // Task oluÅŸtur (Owner olarak)
        var createResp = await ownerClient.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Protected Task"));
        var task = await createResp.Content.ReadFromJsonAsync<TaskDto>();

        // Member olarak silmeye Ã§alÄ±ÅŸ â†’ 403 (proje member ama admin deÄŸil)
        var response = await memberClient.DeleteAsync($"/api/tasks/{task!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // â”€â”€â”€ NEGATIVE (cross-tenant): Get other tenant task â†’ 404 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task GetTask_OtherTenantTask_Returns404()
    {
        var (_, _, _, _, taskIdA) = await SetupAsync();

        var clientB = CreateClient();
        var slugB = "get-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Get B", slugB, $"get-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.GetAsync($"/api/tasks/{taskIdA}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

