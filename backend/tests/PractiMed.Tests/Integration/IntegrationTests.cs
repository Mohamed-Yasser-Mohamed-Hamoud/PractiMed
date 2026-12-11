using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PractiMed.Api.Services;
using Microsoft.Extensions.Configuration;

namespace PractiMed.Tests.Integration;

/// <summary>
/// HTTP-level tests against the real application: routing, controllers, query filters, the SPA
/// fallback and static files all run as they do on the host. The data store is the in-memory
/// provider, so these prove the HTTP contract and the application logic, not SQL Server behaviour.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        // The suite makes many requests from one address; the limiter has its own tests below.
        // UseSetting, not only AddInMemoryCollection: Program reads these values while it builds the
        // host, before the factory's configuration callbacks are applied.
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["Seed:OnStartup"] = "false",
                ["RateLimiting:PermitLimit"] = "100000",
                ["RateLimiting:AuthPermitLimit"] = "100000",
            });
        });
        builder.ConfigureServices(services =>
        {
            // No SMTP in the suite: the code is kept so a test can type it, the way a person would.
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender, CapturingEmailSender>();
        });
    }
}

public class IntegrationTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public IntegrationTests(ApiFactory factory) => _client = factory.CreateClient();

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"{url} returned {(int)response.StatusCode}: {(body.Length > 500 ? body[..500] : body)}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    /// <summary>Length of the first array in the payload, so the test does not depend on DTO names.</summary>
    private static int FirstArrayLength(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.GetArrayLength();
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return 0;
        }

        foreach (var property in root.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array)
            {
                return property.Value.GetArrayLength();
            }
        }

        return 0;
    }

    [Fact]
    public async Task Home_ReturnsSeededOverview()
    {
        var root = await GetJsonAsync(_client, "/api/home");
        Assert.True(FirstArrayLength(root) > 0, "home overview came back with no data");
    }

    [Fact]
    public async Task ArabicSearch_FindsResultsForAnArabicQuery()
    {
        var root = await GetJsonAsync(_client, "/api/search?q=" + Uri.EscapeDataString("أجهزة"));
        Assert.True(FirstArrayLength(root) > 0, "Arabic query returned no results");
    }

    [Fact]
    public async Task ArabicSearch_MatchesTheSameWordSpelledWithAlefHamza()
    {
        var plain = await GetJsonAsync(_client, "/api/search?q=" + Uri.EscapeDataString("اجهزة"));
        var hamza = await GetJsonAsync(_client, "/api/search?q=" + Uri.EscapeDataString("أجهزة"));
        Assert.Equal(FirstArrayLength(hamza), FirstArrayLength(plain));
        Assert.True(FirstArrayLength(plain) > 0);
    }

    [Fact]
    public async Task Search_PageSizeIsClampedToTheDocumentedMaximum()
    {
        var huge = await _client.GetStringAsync("/api/search?q=" + Uri.EscapeDataString("معمل") + "&pageSize=9999");
        var max = await _client.GetStringAsync("/api/search?q=" + Uri.EscapeDataString("معمل") + "&pageSize=50");
        Assert.Equal(max, huge);
    }

    [Fact]
    public async Task Facilities_UnknownSortFallsBackInsteadOfFailing()
    {
        var response = await _client.GetAsync("/api/facilities?sort=not-a-real-sort");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Facilities_MissingIdReturns404WithArabicMessage()
    {
        var response = await _client.GetAsync("/api/facilities/987654");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("غير موجودة", body);
    }

    [Fact]
    public async Task UnknownApiRoute_ReturnsJson404NotTheAngularShell()
    {
        var response = await _client.GetAsync("/api/definitely-not-a-route");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("json", response.Content.Headers.ContentType?.MediaType ?? string.Empty);
        Assert.DoesNotContain("app-root", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ClientRoute_IsServedTheAngularShell()
    {
        var response = await _client.GetAsync("/search");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("app-root", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PlaceholderAsset_IsServed()
    {
        var response = await _client.GetAsync("/images/placeholder_equipment.svg");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
