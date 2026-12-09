using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The strict sign-in policy has to be the one that runs on the credential endpoints, and every other
/// endpoint has to keep the public limit. A global <c>RequireRateLimiting("public-api")</c> on
/// <c>MapControllers()</c> added its metadata after the controllers' own attributes and the limiter
/// uses the last policy metadata it finds, so sign-in silently ran at the public 120-a-minute rate.
/// </summary>
public class RateLimitingPolicyTests
{
    private static async Task<string> CsrfAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/provider/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return payload.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string csrf)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/provider/auth/login")
        {
            Content = JsonContent.Create(new { email = "no-such-provider@example.com", password = "WrongPass!23" })
        };
        message.Headers.Add("X-CSRF-TOKEN", csrf);
        return await client.SendAsync(message);
    }

    [Fact]
    public async Task TheSixthSignInAttemptInTheSameMinute_IsRejectedWith429()
    {
        using var factory = new StrictSignInLimitFactory();
        using var client = factory.CreateClient();
        var csrf = await CsrfAsync(client);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var allowed = await SignInAsync(client, csrf);
            Assert.True(
                allowed.StatusCode != HttpStatusCode.TooManyRequests,
                $"sign-in attempt {attempt} was throttled; the sign-in policy allows 5 attempts a minute");
        }

        var rejected = await SignInAsync(client, csrf);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Contains("json", rejected.Content.Headers.ContentType?.MediaType ?? string.Empty);
        var payload = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(429, payload.GetProperty("statusCode").GetInt32());
        Assert.Contains("وقت قصير", payload.GetProperty("detail").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task TheSignInLimit_IsItsOwnBucket_NotThePublicOne()
    {
        using var factory = new NarrowPublicLimitFactory();
        using var client = factory.CreateClient();

        var csrf = await CsrfAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/governorates")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/governorates")).StatusCode);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var allowed = await SignInAsync(client, csrf);
            Assert.True(
                allowed.StatusCode != HttpStatusCode.TooManyRequests,
                $"sign-in attempt {attempt} was counted against the public bucket");
        }
    }

    [Theory]
    [InlineData("/api/facilities")]
    [InlineData("/api/equipment")]
    [InlineData("/api/training")]
    [InlineData("/api/home")]
    [InlineData("/api/provider/facility")]
    public async Task EveryOtherController_KeepsThePublicApiLimit(string url)
    {
        using var factory = new NarrowPublicLimitFactory();
        using var client = factory.CreateClient();

        await client.GetAsync(url);
        await client.GetAsync(url);
        var rejected = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }
}

/// <summary>The production sign-in limit (5 a minute) with the public limit out of the way.</summary>
public sealed class StrictSignInLimitFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        // UseSetting, not only AddInMemoryCollection: Program reads these while building the host,
        // before the factory's configuration callbacks are applied.
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:WindowSeconds", "60");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "5");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["Seed:OnStartup"] = "false",
                ["RateLimiting:PermitLimit"] = "100000",
                ["RateLimiting:WindowSeconds"] = "60",
                ["RateLimiting:AuthPermitLimit"] = "5",
            });
        });
    }
}

/// <summary>A two-request public window next to the production sign-in limit.</summary>
public sealed class NarrowPublicLimitFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        builder.UseSetting("RateLimiting:PermitLimit", "2");
        builder.UseSetting("RateLimiting:WindowSeconds", "60");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "5");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["Seed:OnStartup"] = "false",
                ["RateLimiting:PermitLimit"] = "2",
                ["RateLimiting:WindowSeconds"] = "60",
                ["RateLimiting:AuthPermitLimit"] = "5",
            });
        });
    }
}
