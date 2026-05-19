using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Notification;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.Notifications;

[Collection("Integration")]
public class NotificationControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public NotificationControllerTests(CustomWebApplicationFactory factory) => _factory = factory;
    private HttpClient CreateClient() => _factory.CreateClient();

    private async Task<HttpClient> SetupAuthenticatedClientAsync()
    {
        var client = CreateClient();
        var slug = "notif-" + Guid.NewGuid().ToString("N")[..8];
        var reg = new RegisterTenantDto("Notif Co", slug, $"notif-{Guid.NewGuid():N}@t.com", "Strong123", "Ada", "Lo");
        var resp = await client.PostAsJsonAsync("/api/auth/register-tenant", reg);
        var result = await resp.Content.ReadFromJsonAsync<RegisterTenantResultDto>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", result!.AccessToken);
        return client;
    }

    // ─── HAPPY: GET /api/notifications → 200 ─────────────────────────────

    [Fact]
    public async Task GetPaged_Returns200()
    {
        var client = await SetupAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/notifications?page=1&pageSize=20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResultDto<NotificationDto>>();
        result.Should().NotBeNull();
    }

    // ─── HAPPY: GET /api/notifications/unread-count → 200 ─────────────────

    [Fact]
    public async Task GetUnreadCount_Returns200()
    {
        var client = await SetupAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/notifications/unread-count");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<NotificationUnreadCountDto>();
        result.Should().NotBeNull();
        result!.Count.Should().BeGreaterThanOrEqualTo(0);
    }

    // ─── HAPPY: POST /api/notifications/read-all → 204 ────────────────────

    [Fact]
    public async Task MarkAllAsRead_Returns204()
    {
        var client = await SetupAuthenticatedClientAsync();

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ─── NEGATIVE (auth): No auth → 401 ──────────────────────────────────

    [Fact]
    public async Task GetPaged_NoAuth_Returns401()
    {
        var client = CreateClient();

        var response = await client.GetAsync("/api/notifications");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
