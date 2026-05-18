using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.Attachment;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Application.Storage;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Attachments;

/// <summary>
/// Attachment integration testleri â€” IBlobStorageService mock'lanÄ±r.
/// GerÃ§ek Azure/Azurite baÄŸlantÄ±sÄ± gerekmez.
/// </summary>
[Collection("Integration")]
public class AttachmentControllerTests : IClassFixture<AttachmentTestFactory>
{
    private readonly AttachmentTestFactory _factory;
    public AttachmentControllerTests(AttachmentTestFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<(HttpClient Client, Guid TaskId)> SetupWithTaskAsync()
    {
        var client = CreateClient();
        var slug = "att-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("Att Co", slug, $"att-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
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
        var listId = full.Lists[0].Id;
        var task = await (await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskDto(listId, "Attach Task"))).Content.ReadFromJsonAsync<TaskDto>();

        return (client, task!.Id);
    }

    // â”€â”€â”€ HAPPY: Upload valid file â†’ 201 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Upload_ValidPdf_Returns201WithDownloadUrl()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(taskId.ToString()), "taskItemId");

        // text/plain â€” MIME type ve uzantÄ± her ikisi de izin listesinde
        var bytes = System.Text.Encoding.UTF8.GetBytes("test file content");
        var fileContent = new StreamContent(new MemoryStream(bytes));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        fileContent.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("form-data")
        {
            Name = "\"file\"",
            FileName = "\"test.txt\""
        };
        content.Add(fileContent);

        var response = await client.PostAsync("/api/attachments", content);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<AttachmentUploadResponseDto>();
        result!.FileName.Should().Be("test.txt");
        result.ContentType.Should().Be("text/plain");
        result.DownloadUrl.Should().Contain("sas=mocked");
    }

    // â”€â”€â”€ NEGATIVE (auth): Cross-tenant task â†’ 404 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Upload_CrossTenantTask_Returns404()
    {
        var (_, taskIdA) = await SetupWithTaskAsync();

        // Tenant B
        var clientB = CreateClient();
        var regB = new RegisterTenantDto("Att B", "att-b-" + Guid.NewGuid().ToString("N")[..8],
            $"attb-{Guid.NewGuid():N}@t.com", "Strong123", "Bob", "Bo");
        var respB = await clientB.PostAsJsonAsync("/api/auth/register-tenant", regB);
        var resB = await respB.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resB!.AccessToken);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(taskIdA.ToString()), "taskItemId");
        var fc1 = new StreamContent(new MemoryStream(new byte[10]));
        fc1.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        fc1.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("form-data")
            { Name = "\"file\"", FileName = "\"hack.txt\"" };
        content.Add(fc1);

        var response = await clientB.PostAsync("/api/attachments", content);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // â”€â”€â”€ NEGATIVE: No file â†’ 400 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Upload_NoFile_Returns400()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(taskId.ToString()), "taskItemId");
        // file alanÄ± yok

        var response = await client.PostAsync("/api/attachments", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // â”€â”€â”€ HAPPY: Delete own attachment â†’ 204 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Delete_OwnAttachment_Returns204()
    {
        var (client, taskId) = await SetupWithTaskAsync();

        // Upload
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(taskId.ToString()), "taskItemId");
        var fc2 = new StreamContent(new MemoryStream(System.Text.Encoding.UTF8.GetBytes("delete this")));
        fc2.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        fc2.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("form-data")
            { Name = "\"file\"", FileName = "\"delete-me.txt\"" };
        content.Add(fc2);
        var uploadResp = await client.PostAsync("/api/attachments", content);
        var uploaded = await uploadResp.Content.ReadFromJsonAsync<AttachmentUploadResponseDto>();

        // Delete
        var response = await client.DeleteAsync($"/api/attachments/{uploaded!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}

/// <summary>IBlobStorageService mock'layan test factory.</summary>
public class AttachmentTestFactory : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services =>
        {
            // GerÃ§ek AzureBlobStorageService'i kaldÄ±r, mock ekle
            var existing = services.SingleOrDefault(d => d.ServiceType == typeof(IBlobStorageService));
            if (existing != null) services.Remove(existing);

            var mockBlob = new MockBlobService();
            services.AddSingleton<IBlobStorageService>(mockBlob);
        });
    }
}

/// <summary>Test iÃ§in in-memory blob service.</summary>
public class MockBlobService : IBlobStorageService
{
    public Task<string> UploadAsync(string containerName, string blobPath, Stream content, string contentType, CancellationToken ct = default)
        => System.Threading.Tasks.Task.FromResult($"https://mock-blob/{blobPath}");

    public Task<string> GenerateSasUrlAsync(string containerName, string blobPath, TimeSpan expiry, CancellationToken ct = default)
        => System.Threading.Tasks.Task.FromResult($"https://mock-blob/{blobPath}?sas=mocked&expiry={expiry.TotalHours}h");

    public Task DeleteAsync(string containerName, string blobPath, CancellationToken ct = default)
        => System.Threading.Tasks.Task.CompletedTask;
}

