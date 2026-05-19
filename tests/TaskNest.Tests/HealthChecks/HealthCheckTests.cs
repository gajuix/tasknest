using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Tests.Helpers;

namespace TaskNest.Tests.HealthChecks;

[Collection("Integration")]
public class HealthCheckTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    public HealthCheckTests(CustomWebApplicationFactory factory) => _factory = factory;

    // ─── /health/live → her zaman 200 ─────────────────────────────────────

    [Fact]
    public async Task LiveEndpoint_Always_Returns200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ─── /health → InMemory DB ile Healthy ────────────────────────────────

    [Fact]
    public async Task HealthEndpoint_WithInMemoryDb_Returns200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        // InMemory DB: Healthy. Blob: Degraded (Azurite yok).
        // Her ikisi de 200 HTTP döner (Unhealthy=503, Degraded=200).
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
