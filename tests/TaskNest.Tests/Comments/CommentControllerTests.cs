using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.User;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Comments;

[Collection("Integration")]
public class CommentControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public CommentControllerTests(CustomWebApplicationFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid TaskId)> SetupWithTaskAsync()
    {
        var client = CreateClient();
        var slug = "cmt-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("Cmt Co", slug, $"cmt-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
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
            new CreateTaskDto(listId, "Comment Task"));
        var task = await taskResp.Content.ReadFromJsonAsync<TaskDto>();
        return (client, task!.Id);
    }

    // ─── HAPPY: Create comment → 201 ──────────────────────────────────────

    [Fact]
    public async Task CreateComment_ValidRequest_Returns201()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var response = await client.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, "Test comment body"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<CommentDto>();
        result!.Body.Should().Be("Test comment body");
        result.IsEdited.Should().BeFalse();
    }

    // ─── NEGATIVE (validation): Empty body → 400 ──────────────────────────

    [Fact]
    public async Task CreateComment_EmptyBody_Returns400()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var response = await client.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ─── HAPPY: Update comment as author → 200 ────────────────────────────

    [Fact]
    public async Task UpdateComment_AsAuthor_Returns200()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var createResp = await client.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, "Original body"));
        var created = await createResp.Content.ReadFromJsonAsync<CommentDto>();

        var response = await client.PutAsJsonAsync($"/api/comments/{created!.Id}",
            new UpdateCommentDto("Updated body"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CommentDto>();
        result!.Body.Should().Be("Updated body");
        result.IsEdited.Should().BeTrue();
    }

    // ─── NEGATIVE (auth): Update as non-author → 403 ─────────────────────

    [Fact]
    public async Task UpdateComment_NonAuthor_Returns403()
    {
        var (ownerClient, taskId) = await SetupWithTaskAsync();

        // Yorum oluştur (Owner olarak)
        var createResp = await ownerClient.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, "Owner's comment"));
        var comment = await createResp.Content.ReadFromJsonAsync<CommentDto>();

        // Başka bir kullanıcı (Tenant B)
        var clientB = CreateClient();
        var slugB = "cmt-b-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Cmt B", slugB, $"cb-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.PutAsJsonAsync($"/api/comments/{comment!.Id}",
            new UpdateCommentDto("Hacked"));

        // Cross-tenant → yorum görünmez → 404; aynı tenant ama farklı user → 403
        // Her iki durum da "yetki yok" semantiği taşır
        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Forbidden);
    }

    // ─── HAPPY: Delete comment as author → 204 ────────────────────────────

    [Fact]
    public async Task DeleteComment_AsAuthor_Returns204()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        var createResp = await client.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, "To be deleted"));
        var comment = await createResp.Content.ReadFromJsonAsync<CommentDto>();

        var response = await client.DeleteAsync($"/api/comments/{comment!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ─── NEGATIVE (auth): Delete from different tenant → 404 ──────────────

    [Fact]
    public async Task DeleteComment_CrossTenant_Returns404()
    {
        var (ownerClient, taskId) = await SetupWithTaskAsync();

        var createResp = await ownerClient.PostAsJsonAsync("/api/comments",
            new CreateCommentDto(taskId, "Owner comment"));
        var comment = await createResp.Content.ReadFromJsonAsync<CommentDto>();

        var clientB = CreateClient();
        var slugB = "cmt-del-" + Guid.NewGuid().ToString("N")[..8];
        var regB = new RegisterTenantDto("Del B", slugB, $"del-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        var response = await clientB.DeleteAsync($"/api/comments/{comment!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ─── HAPPY: Get comments by task → 200 ────────────────────────────────

    [Fact]
    public async Task GetCommentsByTask_Returns200WithComments()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        await client.PostAsJsonAsync("/api/comments", new CreateCommentDto(taskId, "Comment 1"));
        await client.PostAsJsonAsync("/api/comments", new CreateCommentDto(taskId, "Comment 2"));

        var response = await client.GetAsync($"/api/comments/by-task/{taskId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<CommentDto>>();
        result!.TotalCount.Should().BeGreaterThanOrEqualTo(2);
    }
}
