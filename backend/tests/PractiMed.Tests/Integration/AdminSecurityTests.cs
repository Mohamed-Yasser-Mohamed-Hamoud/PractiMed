using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The security half of the brief: an anonymous caller, a student or a provider never reaches an admin
/// endpoint, permissions are enforced on the server, only a Super Admin manages the team, no public
/// route creates an admin, and the one-time provisioning works exactly once.
/// </summary>
public class AdminSecurityTests : IClassFixture<AdminApiFactory>
{
    private readonly AdminApiFactory _factory;

    public AdminSecurityTests(AdminApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/api/admin/providers")]
    [InlineData("/api/admin/providers/1")]
    [InlineData("/api/admin/dashboard")]
    [InlineData("/api/admin/team")]
    [InlineData("/api/admin/articles")]
    [InlineData("/api/admin/students")]
    [InlineData("/api/admin/audit")]
    [InlineData("/api/admin/auth/me")]
    public async Task Anonymous_CannotReachTheAdminApi(string url)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/admin/providers")]
    [InlineData("/api/admin/dashboard")]
    [InlineData("/api/admin/team")]
    [InlineData("/api/admin/audit")]
    public async Task AProviderSession_CannotReachTheAdminApi(string url)
    {
        var (provider, _) = await Api.ProviderAsync(_factory, $"guard-{Guid.NewGuid():N}@example.com", "معمل حماية");

        var response = await provider.GetAsync(url);
        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            $"{url} answered {(int)response.StatusCode} for a provider session");
    }

    [Fact]
    public async Task AProvider_CannotPostToAnAdminEndpoint()
    {
        var (provider, facilityId) = await Api.ProviderAsync(_factory, $"guard-post-{Guid.NewGuid():N}@example.com", "معمل حماية ثانٍ");

        var response = await Api.SendAsync(provider, HttpMethod.Post, $"/api/admin/providers/{facilityId}/plan",
            new { plan = "Gold", startsAt = DateTime.UtcNow.ToString("o"), expiresAt = DateTime.UtcNow.AddYears(1).ToString("o") },
            csrfPath: "/api/provider/auth/csrf");

        Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Free", plan.GetProperty("plan").GetString());
    }

    [Fact]
    public async Task AProvider_CannotSmuggleAPlanThroughTheFacilityUpdate()
    {
        var (provider, _) = await Api.ProviderAsync(_factory, $"smuggle-{Guid.NewGuid():N}@example.com", "معمل تهريب الباقة");

        var response = await Api.SendAsync(provider, HttpMethod.Put, "/api/provider/facility", new
        {
            nameAr = "معمل تهريب الباقة",
            descriptionAr = "محاولة تعديل الباقة من داخل نموذج الملف التعريفي للمنشأة عبر الطلب اليدوي.",
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ٩",
            workingHours = (string?)null,
            supervisionPolicyAr = (string?)null,
            phoneNumber = "01000000002",
            whatsAppNumber = (string?)null,
            email = (string?)null,
            website = (string?)null,
            specialtyIds = new[] { 1 },
            plan = "Gold",
            planExpiresAt = DateTime.UtcNow.AddYears(5).ToString("o")
        }, csrfPath: "/api/provider/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Free", plan.GetProperty("plan").GetString());
        Assert.False(plan.GetProperty("isGold").GetBoolean());
    }

    [Theory]
    [InlineData("/api/admin/auth/register")]
    [InlineData("/api/admin/register")]
    [InlineData("/api/admin/team/register")]
    public async Task ThereIsNoPublicAdminRegistration(string url)
    {
        using var client = _factory.CreateClient();
        var response = await Api.SendAsync(client, HttpMethod.Post, url, new
        {
            fullName = "متسلل",
            email = $"intruder-{Guid.NewGuid():N}@example.com",
            password = "Adm1n!Passw0rd2026"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Setup_RequiresTheConfiguredToken()
    {
        using var client = _factory.CreateClient();

        var response = await Api.SendAsync(client, HttpMethod.Post, "/api/admin/setup", new
        {
            fullName = "محاولة",
            email = $"nobody-{Guid.NewGuid():N}@example.com",
            password = "Sup3rAdmin!Passw0rd",
            bootstrapToken = "not-the-token"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Setup_ExistsOnlyWhileThereIsNoSuperAdmin()
    {
        // Signs in (and provisions on the first run of the class), then asks the status endpoint again.
        using var admin = await Api.SuperAdminAsync(_factory);

        // The status route no longer tells anyone whether a bootstrap token is configured or whether
        // a Super Admin exists: it answers 204 with no body, whatever the server's state.
        var status = await admin.GetAsync("/api/admin/setup/status");
        Assert.Equal(HttpStatusCode.NoContent, status.StatusCode);
        Assert.Equal(string.Empty, await status.Content.ReadAsStringAsync());

        var second = await Api.SendAsync(admin, HttpMethod.Post, "/api/admin/setup", new
        {
            fullName = "مدير ثانٍ",
            email = $"second-{Guid.NewGuid():N}@example.com",
            password = "Sup3rAdmin!Passw0rd",
            bootstrapToken = AdminApiFactory.BootstrapToken
        });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task ProviderCredentials_DoNotOpenTheAdminPanel()
    {
        var email = $"cross-{Guid.NewGuid():N}@example.com";
        await Api.ProviderAsync(_factory, email, "معمل الدخول المتقاطع");

        using var client = _factory.CreateClient();
        var response = await Api.SendAsync(client, HttpMethod.Post, "/api/admin/auth/login", new
        {
            email,
            password = "Str0ngPass!23"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnAdminWithoutTheSubscriptionPermission_CannotChangeAPlan()
    {
        using var superAdmin = await Api.SuperAdminAsync(_factory);
        var email = $"reviewer-{Guid.NewGuid():N}@example.com";

        var created = await Api.SendAsync(superAdmin, HttpMethod.Post, "/api/admin/team", new
        {
            fullName = "مدير المراجعة",
            email,
            password = Api.AdminPassword,
            permissions = new[] { "providers.approve" }
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var (_, facilityId) = await Api.ProviderAsync(_factory, $"perm-{Guid.NewGuid():N}@example.com", "معمل الصلاحيات");

        using var adminClient = _factory.CreateClient();
        var login = await Api.SendAsync(adminClient, HttpMethod.Post, "/api/admin/auth/login", new { email, password = Api.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var approve = await Api.ApproveAsync(adminClient, facilityId);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        var planChange = await Api.GoldAsync(adminClient, facilityId);
        Assert.Equal(HttpStatusCode.Forbidden, planChange.StatusCode);

        var team = await adminClient.GetAsync("/api/admin/team");
        Assert.Equal(HttpStatusCode.Forbidden, team.StatusCode);

        var selfPromotion = await Api.SendAsync(adminClient, HttpMethod.Post, "/api/admin/team", new
        {
            fullName = "ترقية ذاتية",
            email = $"self-{Guid.NewGuid():N}@example.com",
            password = Api.AdminPassword,
            permissions = new[] { "subscriptions.manage" }
        });
        Assert.Equal(HttpStatusCode.Forbidden, selfPromotion.StatusCode);
    }

    [Fact]
    public async Task TheAuditLog_RecordsWhoDidWhat()
    {
        using var superAdmin = await Api.SuperAdminAsync(_factory);
        var (_, facilityId) = await Api.ProviderAsync(_factory, $"audit-{Guid.NewGuid():N}@example.com", "معمل التدقيق");

        await Api.ApproveAsync(superAdmin, facilityId);
        await Api.GoldAsync(superAdmin, facilityId);

        var audit = await Api.JsonAsync(await superAdmin.GetAsync("/api/admin/audit?pageSize=50"));
        var actions = audit.GetProperty("items").EnumerateArray()
            .Select(a => a.GetProperty("action").GetString())
            .ToList();

        Assert.Contains("provider.approved", actions);
        Assert.Contains("plan.changed", actions);

        var planRow = audit.GetProperty("items").EnumerateArray()
            .First(a => a.GetProperty("action").GetString() == "plan.changed");
        Assert.Equal(Api.SuperAdminEmail, planRow.GetProperty("actorEmail").GetString());
        Assert.Equal(facilityId, planRow.GetProperty("targetId").GetInt32());
    }

    [Fact]
    public async Task AdminWrites_RequireAnAntiforgeryToken()
    {
        using var superAdmin = await Api.SuperAdminAsync(_factory);
        var (_, facilityId) = await Api.ProviderAsync(_factory, $"csrf-{Guid.NewGuid():N}@example.com", "معمل الحماية من CSRF");

        var withoutToken = await Api.SendAsync(superAdmin, HttpMethod.Post, $"/api/admin/providers/{facilityId}/approval",
            new { decision = "Approved" }, withCsrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }
}

/// <summary>The setup route must not exist at all when no bootstrap token is configured.</summary>
public class AdminSetupWithoutTokenTests : IClassFixture<NoBootstrapApiFactory>
{
    private readonly NoBootstrapApiFactory _factory;

    public AdminSetupWithoutTokenTests(NoBootstrapApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Setup_IsNotFoundWhenNoBootstrapTokenIsConfigured()
    {
        using var client = _factory.CreateClient();

        // Same answer with no token configured: the route discloses nothing either way.
        var status = await client.GetAsync("/api/admin/setup/status");
        Assert.Equal(HttpStatusCode.NoContent, status.StatusCode);
        Assert.Equal(string.Empty, await status.Content.ReadAsStringAsync());

        var attempt = await Api.SendAsync(client, HttpMethod.Post, "/api/admin/setup", new
        {
            fullName = "محاولة",
            email = "nobody@practimed.test",
            password = "Sup3rAdmin!Passw0rd",
            bootstrapToken = "anything"
        });

        Assert.Equal(HttpStatusCode.NotFound, attempt.StatusCode);
    }
}
