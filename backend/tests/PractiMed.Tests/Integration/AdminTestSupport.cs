using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PractiMed.Api.Services;
using Microsoft.Extensions.Configuration;

namespace PractiMed.Tests.Integration;

/// <summary>Hosts the real app for the admin and plan suites, with a bootstrap token configured.</summary>
public sealed class AdminApiFactory : WebApplicationFactory<Program>
{
    public const string BootstrapToken = "test-bootstrap-token-0123456789";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
        builder.UseSetting("Admin:BootstrapToken", BootstrapToken);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["Seed:OnStartup"] = "false",
                ["RateLimiting:PermitLimit"] = "100000",
                ["RateLimiting:AuthPermitLimit"] = "100000",
                ["Admin:BootstrapToken"] = BootstrapToken,
                ["Analytics:Salt"] = "integration-test-salt"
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

/// <summary>The same host with no bootstrap token configured: the setup route must not exist.</summary>
public sealed class NoBootstrapApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("InMemoryDatabaseName", "PractiMedTests-" + Guid.NewGuid().ToString("N"));
        builder.UseSetting("Seed:OnStartup", "false");
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
    }
}

/// <summary>Small HTTP helpers so the tests read as the flows they describe.</summary>
public static class Api
{
    public const string SuperAdminEmail = "owner@practimed.test";
    public const string SuperAdminPassword = "Sup3rAdmin!Passw0rd";
    public const string AdminPassword = "Adm1n!Passw0rd2026";

    public static async Task<string> CsrfAsync(HttpClient client, string path = "/api/admin/auth/csrf")
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString()!;
    }

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object? body = null,
        bool withCsrf = true,
        string csrfPath = "/api/admin/auth/csrf")
    {
        var message = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        if (withCsrf)
        {
            message.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(client, csrfPath));
        }

        return await client.SendAsync(message);
    }

    public static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    /// <summary>Provisions the one Super Admin (or signs in if an earlier test already did).</summary>
    public static async Task<HttpClient> SuperAdminAsync(AdminApiFactory factory)
    {
        var client = factory.CreateClient();

        var setup = await SendAsync(client, HttpMethod.Post, "/api/admin/setup", new
        {
            fullName = "مالك المنصة",
            email = SuperAdminEmail,
            password = SuperAdminPassword,
            bootstrapToken = AdminApiFactory.BootstrapToken
        });

        // 200 the first time in this database, 409 once the account exists.
        Assert.True(
            setup.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict,
            $"setup returned {(int)setup.StatusCode}: {await setup.Content.ReadAsStringAsync()}");

        var login = await SendAsync(client, HttpMethod.Post, "/api/admin/auth/login", new
        {
            email = SuperAdminEmail,
            password = SuperAdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return client;
    }

    /// <summary>Types the code the app mailed to that address, the way a person would.</summary>
    public static async Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string email, string role = "student")
    {
        var code = TestMailbox.Last(email)
            ?? throw new InvalidOperationException($"No code was mailed to {email}.");
        var csrf = await client.GetAsync($"/api/{role}/auth/csrf");
        var token = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString()!;
        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/{role}/auth/verify-code")
        {
            Content = JsonContent.Create(new { email, code })
        };
        message.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(message);
    }

    /// <summary>Registers a provider and returns the client (signed in) and its facility id.</summary>
    public static async Task<(HttpClient Client, int FacilityId)> ProviderAsync(
        WebApplicationFactory<Program> factory,
        string email,
        string facilityName,
        int[]? specialtyIds = null)
    {
        var client = factory.CreateClient();
        var register = await SendAsync(client, HttpMethod.Post, "/api/provider/auth/register", new
        {
            fullName = "مسؤول المنشأة",
            email,
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = facilityName,
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "منشأة طبية للاختبار الآلي، تقدم خدمات تشخيصية وتدريبية معتمدة.",
            phoneNumber = "01000000000",
            contactEmail = email,
            website = (string?)null,
            specialtyIds = specialtyIds ?? new[] { 1 }
        }, csrfPath: "/api/provider/auth/csrf");

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        // The account opens with the mailed code, then /me carries the facility it now owns.
        var verify = await ConfirmAsync(client, email, "provider");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var payload = await JsonAsync(await client.GetAsync("/api/provider/auth/me"));
        return (client, payload.GetProperty("facility").GetProperty("id").GetInt32());
    }

    public static Task<HttpResponseMessage> ApproveAsync(HttpClient admin, int facilityId, string decision = "Approved") =>
        SendAsync(admin, HttpMethod.Post, $"/api/admin/providers/{facilityId}/approval", new { decision, note = "اختبار" });

    public static Task<HttpResponseMessage> SetPlanAsync(
        HttpClient admin,
        int facilityId,
        string plan,
        DateTime? startsAt,
        DateTime? expiresAt,
        string? note = null) =>
        SendAsync(admin, HttpMethod.Post, $"/api/admin/providers/{facilityId}/plan", new
        {
            plan,
            startsAt = startsAt?.ToString("o"),
            expiresAt = expiresAt?.ToString("o"),
            note
        });

    public static Task<HttpResponseMessage> GoldAsync(HttpClient admin, int facilityId, int days = 30) =>
        SetPlanAsync(admin, facilityId, "Gold", DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddDays(days), "ترقية يدوية للاختبار");

    public static Task<HttpResponseMessage> FreeAsync(HttpClient admin, int facilityId) =>
        SetPlanAsync(admin, facilityId, "Free", null, null, "رجوع إلى المجانية");
}
