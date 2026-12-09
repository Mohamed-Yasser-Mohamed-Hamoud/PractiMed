using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Security headers on every response, the search query bound, and the rate limiter's rejection shape.
/// </summary>
public class SecurityAndLimitsTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public SecurityAndLimitsTests(ApiFactory factory) => _client = factory.CreateClient();

    [Theory]
    [InlineData("/")]
    [InlineData("/api/home")]
    [InlineData("/api/search?q=PCR")]
    public async Task EveryResponse_CarriesTheSecurityHeaders(string url)
    {
        var response = await _client.GetAsync(url);
        var headers = response.Headers;

        Assert.Equal("nosniff", headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", headers.GetValues("Referrer-Policy").Single());

        var csp = headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("object-src 'none'", csp);
        // The Google sign-in button needs its own origin for the script, the button frame and the
        // redirect form; a browser that refuses them shows a broken sign-in page.
        Assert.Contains("https://accounts.google.com", csp);
        Assert.Contains("frame-src https://accounts.google.com", csp);
        Assert.Contains("form-action 'self' https://accounts.google.com", csp);

        Assert.False(headers.Contains("Server"), "the Server header must not be advertised");
    }

    [Fact]
    public async Task Hsts_IsOnlySentOverHttps()
    {
        var response = await _client.GetAsync("/");

        // The test host speaks plain HTTP, so HSTS must be absent here and present behind TLS.
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task SearchQueryOverTheLimit_IsRejectedInArabic()
    {
        var response = await _client.GetAsync("/api/search?q=" + new string('ا', 200));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("طويلة", body);
    }

    [Fact]
    public async Task SearchQueryAtTheLimit_IsAccepted()
    {
        var response = await _client.GetAsync("/api/search?q=" + new string('ا', 120));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

/// <summary>A host with a two-request window, so the limiter can be observed without flooding.</summary>
public sealed class LowLimitFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        builder.UseSetting("RateLimiting:PermitLimit", "2");
        builder.UseSetting("RateLimiting:WindowSeconds", "60");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["Seed:OnStartup"] = "false",
                ["RateLimiting:PermitLimit"] = "2",
                ["RateLimiting:WindowSeconds"] = "60",
            });
        });
    }
}

public class RateLimitingTests
{
    [Fact]
    public async Task PastTheLimit_Answers429WithArabicJson()
    {
        using var factory = new LowLimitFactory();
        var _client = factory.CreateClient();
        await _client.GetAsync("/api/governorates");
        await _client.GetAsync("/api/governorates");

        var rejected = await _client.GetAsync("/api/governorates");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Contains("json", rejected.Content.Headers.ContentType?.MediaType ?? string.Empty);

        var payload = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(429, payload.GetProperty("statusCode").GetInt32());
        Assert.Contains("وقت قصير", payload.GetProperty("detail").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task TheLimit_DoesNotBlockTheAngularShell()
    {
        using var factory = new LowLimitFactory();
        var _client = factory.CreateClient();
        await _client.GetAsync("/api/governorates");
        await _client.GetAsync("/api/governorates");

        var shell = await _client.GetAsync("/search");

        Assert.Equal(HttpStatusCode.OK, shell.StatusCode);
    }
}
