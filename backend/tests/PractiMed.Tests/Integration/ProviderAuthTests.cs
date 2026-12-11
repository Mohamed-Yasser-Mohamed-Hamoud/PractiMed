using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PractiMed.Api.Data;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Registration, sign-in, sign-out, the antiforgery requirement and the provider-only policy, driven
/// through the real HTTP pipeline. Cookie handling is the client's, so the tests see exactly what a
/// browser would. In-memory store: the SQL Server transaction behaviour is not exercised here.
/// </summary>
public class ProviderAuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ProviderAuthTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> CsrfTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/provider/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return payload.GetProperty("token").GetString()!;
    }

    private static object Registration(string email, string? facilityName = null) => new
    {
        fullName = "مسؤول المعمل",
        email,
        password = "Str0ngPass!23",
        confirmPassword = "Str0ngPass!23",
        facilityNameAr = facilityName ?? "معمل الاختبار المركزي",
        facilityTypeId = 1,
        governorateId = 1,
        cityArea = "المحلة الكبرى",
        address = "شارع الاختبار ١٢",
        descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
        phoneNumber = "01000000000",
        contactEmail = email,
        website = (string?)null,
        specialtyIds = new[] { 1 }
    };

    /// <summary>
    /// The antiforgery token is bound to the signed-in identity, so the portal (and these tests)
    /// fetch a fresh one whenever the session changes.
    /// </summary>
    private async Task<HttpResponseMessage> PostWithCsrfAsync(HttpClient client, string url, object body) =>
        await PostJsonAsync(client, url, body, await CsrfTokenAsync(client));

    private async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string url, object body, string? csrf)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        if (csrf is not null)
        {
            message.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await client.SendAsync(message);
    }

    [Fact]
    public async Task Register_CreatesAProviderWithAPendingFacility()
    {
        using var client = _factory.CreateClient();

        var response = await PostWithCsrfAsync(client, "/api/provider/auth/register", Registration("owner-a@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var pending = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("owner-a@example.com", pending.GetProperty("email").GetString());
        Assert.True(pending.GetProperty("emailSent").GetBoolean());

        // No session at sign-up: the account stays closed until the mailed code is typed.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/provider/auth/me")).StatusCode);

        var verify = await Api.ConfirmAsync(client, "owner-a@example.com", "provider");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var me = JsonDocument.Parse(await verify.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Provider", me.GetProperty("role").GetString());
        Assert.Equal("Pending", me.GetProperty("facility").GetProperty("approvalStatus").GetString());

        var meAgain = await client.GetAsync("/api/provider/auth/me");
        Assert.Equal(HttpStatusCode.OK, meAgain.StatusCode);
    }

    [Fact]
    public async Task Register_StoresAHashAndNeverThePassword()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/provider/auth/register", Registration("owner-hash@example.com"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Email == "owner-hash@example.com");

        Assert.NotNull(user.PasswordHash);
        Assert.DoesNotContain("Str0ngPass!23", user.PasswordHash!);
        Assert.False(string.IsNullOrEmpty(user.SecurityStamp));
    }

    [Fact]
    public async Task Register_RejectsADuplicateEmail()
    {
        using var client = _factory.CreateClient();
        var body = Registration("owner-dup@example.com");
        await PostWithCsrfAsync(client, "/api/provider/auth/register", body);

        var second = await PostWithCsrfAsync(client, "/api/provider/auth/register", body);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("مسجل بالفعل", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_WithoutTheAntiforgeryHeader_IsRejected()
    {
        using var client = _factory.CreateClient();
        await CsrfTokenAsync(client);

        var response = await PostJsonAsync(client, "/api/provider/auth/register", Registration("owner-nocsrf@example.com"), null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_IgnoresAnyAttemptToChooseARole()
    {
        using var client = _factory.CreateClient();
        var body = new Dictionary<string, object?>
        {
            ["fullName"] = "محاول صلاحيات",
            ["email"] = "owner-role@example.com",
            ["password"] = "Str0ngPass!23",
            ["confirmPassword"] = "Str0ngPass!23",
            ["facilityNameAr"] = "معمل محاولة",
            ["facilityTypeId"] = 1,
            ["governorateId"] = 1,
            ["cityArea"] = "القاهرة",
            ["address"] = "شارع ١",
            ["descriptionAr"] = "وصف كافٍ للاختبار يتجاوز عشرين حرفاً بكل تأكيد.",
            ["specialtyIds"] = new[] { 1 },
            ["roleId"] = 3,
            ["role"] = "Admin",
            ["isAdmin"] = true
        };

        var response = await PostWithCsrfAsync(client, "/api/provider/auth/register", body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var user = await db.Users.AsNoTracking().Include(u => u.Role).FirstAsync(u => u.Email == "owner-role@example.com");
        Assert.Equal("Provider", user.Role.Name);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTheProvider()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/provider/auth/register", Registration("owner-login@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(client, "owner-login@example.com", "provider")).StatusCode);
        await client.PostAsync("/api/provider/auth/logout", null);

        var login = await PostWithCsrfAsync(client, "/api/provider/auth/login",
            new { email = "owner-login@example.com", password = "Str0ngPass!23" });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/provider/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData("owner-login2@example.com", "wrong-password")]
    [InlineData("nobody@example.com", "Str0ngPass!23")]
    public async Task Login_WithBadCredentials_IsRejectedTheSameWay(string email, string password)
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/provider/auth/register", Registration("owner-login2@example.com"));

        var login = await PostWithCsrfAsync(client, "/api/provider/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Contains("غير صحيحة", await login.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/provider/auth/register", Registration("owner-logout@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(client, "owner-logout@example.com", "provider")).StatusCode);

        var logout = await PostWithCsrfAsync(client, "/api/provider/auth/logout", new { });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var me = await client.GetAsync("/api/provider/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutASession_Answers401InArabic()
    {
        using var client = _factory.CreateClient();

        var me = await client.GetAsync("/api/provider/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Contains("تسجيل الدخول", await me.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PublicEndpoints_StillAnswerWithoutAnyAccount()
    {
        using var client = _factory.CreateClient();

        foreach (var url in new[] { "/api/search?q=PCR", "/api/home", "/api/governorates", "/api/equipment?pageSize=5" })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
