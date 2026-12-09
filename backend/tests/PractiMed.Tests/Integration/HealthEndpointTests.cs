using System.Net;
using System.Text.Json;

namespace PractiMed.Tests.Integration;

/// <summary>
/// /health is what the hosting panel and any uptime monitor call. It has to answer without a
/// session, without a CSRF token and without touching a table, and it has to say plainly whether the
/// database is reachable.
/// </summary>
public class HealthEndpointTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task HealthAnswersOkWithoutASession()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("ok", payload.GetProperty("status").GetString());
        Assert.True(payload.GetProperty("database").GetBoolean());
    }

    [Fact]
    public async Task HealthIsNotUnderTheApiPrefix()
    {
        // /api/health is not a route: the API 404 shape must stay, so a monitor cannot mistake a
        // missing endpoint for a healthy service.
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
