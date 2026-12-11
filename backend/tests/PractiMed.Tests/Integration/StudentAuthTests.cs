using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PractiMed.Api.Data;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Student registration, sign-in and the separation from the provider account type, driven through
/// the real HTTP pipeline. There is no verification-code step: email plus password is the whole flow.
/// </summary>
public class StudentAuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public StudentAuthTests(ApiFactory factory) => _factory = factory;

    internal static object Registration(string email, int academicYear = 3) => new
    {
        fullName = "سارة عبد الرحمن",
        email,
        phoneNumber = "01122334455",
        university = "جامعة المنصورة",
        academicYear,
        password = "Str0ngPass!23",
        confirmPassword = "Str0ngPass!23"
    };

    internal static async Task<string> CsrfTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/student/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return payload.GetProperty("token").GetString()!;
    }

    internal static async Task<HttpResponseMessage> PostJsonAsync(
        HttpClient client, string url, object body, string? csrf)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        if (csrf is not null)
        {
            message.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await client.SendAsync(message);
    }

    internal static async Task<HttpResponseMessage> PostWithCsrfAsync(HttpClient client, string url, object body) =>
        await PostJsonAsync(client, url, body, await CsrfTokenAsync(client));

    internal static async Task<HttpResponseMessage> SendWithCsrfAsync(
        HttpClient client, HttpMethod method, string url, object? body)
    {
        var message = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        message.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync(client));
        return await client.SendAsync(message);
    }

    internal static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    [Fact]
    public async Task Register_CreatesAStudentAccountWithAProfile()
    {
        using var client = _factory.CreateClient();

        var response = await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-a@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var pending = await JsonAsync(response);
        Assert.Equal("student-a@example.com", pending.GetProperty("email").GetString());
        Assert.True(pending.GetProperty("emailSent").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/student/auth/me")).StatusCode);

        var verify = await Api.ConfirmAsync(client, "student-a@example.com");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var me = await JsonAsync(verify);
        Assert.Equal("سارة عبد الرحمن", me.GetProperty("fullName").GetString());
        Assert.Equal("جامعة المنصورة", me.GetProperty("university").GetString());
        Assert.Equal(3, me.GetProperty("academicYear").GetInt32());
        Assert.Equal(0, me.GetProperty("reviewCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("averageRating").ValueKind);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var user = await db.Users.AsNoTracking().Include(u => u.Role)
            .FirstAsync(u => u.Email == "student-a@example.com");
        Assert.Equal("Student", user.Role.Name);
        Assert.True(await db.StudentProfiles.AnyAsync(p => p.UserId == user.Id));
    }

    [Fact]
    public async Task Register_StoresAHashAndNeverThePassword()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-hash@example.com"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Email == "student-hash@example.com");

        Assert.NotNull(user.PasswordHash);
        Assert.DoesNotContain("Str0ngPass!23", user.PasswordHash!);
        Assert.False(string.IsNullOrEmpty(user.SecurityStamp));
    }

    [Fact]
    public async Task Register_RejectsADuplicateEmail()
    {
        using var client = _factory.CreateClient();
        var body = Registration("student-dup@example.com");
        await PostWithCsrfAsync(client, "/api/student/auth/register", body);

        var second = await PostWithCsrfAsync(client, "/api/student/auth/register", body);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("مسجل بالفعل", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_RejectsAnEmailAProviderAlreadyUses()
    {
        // One email is one account across both account types, so a student cannot take over a
        // provider's address by registering with it.
        using var provider = _factory.CreateClient();
        var providerBody = new
        {
            fullName = "مسؤول المعمل",
            email = "shared-address@example.com",
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = "معمل الاختبار المركزي",
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
            specialtyIds = new[] { 1 }
        };
        var csrf = await CsrfTokenAsync(provider);
        var registered = await PostJsonAsync(provider, "/api/provider/auth/register", providerBody, csrf);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var student = _factory.CreateClient();
        var response = await PostWithCsrfAsync(
            student, "/api/student/auth/register", Registration("shared-address@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithoutTheAntiforgeryHeader_IsRejected()
    {
        using var client = _factory.CreateClient();
        await CsrfTokenAsync(client);

        var response = await PostJsonAsync(
            client, "/api/student/auth/register", Registration("student-nocsrf@example.com"), null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_IgnoresAnyAttemptToChooseARole()
    {
        using var client = _factory.CreateClient();
        var body = new Dictionary<string, object?>
        {
            ["fullName"] = "طالب يحاول الصلاحيات",
            ["email"] = "student-role@example.com",
            ["phoneNumber"] = "01000000000",
            ["university"] = "جامعة القاهرة",
            ["academicYear"] = 2,
            ["password"] = "Str0ngPass!23",
            ["confirmPassword"] = "Str0ngPass!23",
            ["roleId"] = 3,
            ["role"] = "Admin",
            ["isAdmin"] = true
        };

        var response = await PostWithCsrfAsync(client, "/api/student/auth/register", body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var user = await db.Users.AsNoTracking().Include(u => u.Role)
            .FirstAsync(u => u.Email == "student-role@example.com");
        Assert.Equal("Student", user.Role.Name);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(0)]
    public async Task Register_RejectsAnAcademicYearOutsideOneToSeven(int academicYear)
    {
        using var client = _factory.CreateClient();

        var response = await PostWithCsrfAsync(
            client, "/api/student/auth/register", Registration($"student-year{academicYear}@example.com", academicYear));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_OpensTheStudentSession()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-login@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(client, "student-login@example.com")).StatusCode);
        await client.PostAsync("/api/student/auth/logout", null);

        var login = await PostWithCsrfAsync(client, "/api/student/auth/login",
            new { email = "student-login@example.com", password = "Str0ngPass!23" });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/student/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WithBadCredentials_IsRejectedTheSameWay()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-badlogin@example.com"));

        var wrongPassword = await PostWithCsrfAsync(client, "/api/student/auth/login",
            new { email = "student-badlogin@example.com", password = "not-the-password" });
        var unknownEmail = await PostWithCsrfAsync(client, "/api/student/auth/login",
            new { email = "nobody-student@example.com", password = "Str0ngPass!23" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Contains("غير صحيحة", await wrongPassword.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StudentLogin_RefusesAProviderAccount()
    {
        using var provider = _factory.CreateClient();
        var csrf = await CsrfTokenAsync(provider);
        var registered = await PostJsonAsync(provider, "/api/provider/auth/register", new
        {
            fullName = "مسؤول المعمل",
            email = "provider-not-student@example.com",
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = "معمل الاختبار المركزي",
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
            specialtyIds = new[] { 1 }
        }, csrf);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var student = _factory.CreateClient();
        var login = await PostWithCsrfAsync(student, "/api/student/auth/login",
            new { email = "provider-not-student@example.com", password = "Str0ngPass!23" });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task ProviderLogin_RefusesAStudentAccount()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-not-provider@example.com"));
        await client.PostAsync("/api/student/auth/logout", null);

        var csrf = await CsrfTokenAsync(client);
        var login = await PostJsonAsync(client, "/api/provider/auth/login",
            new { email = "student-not-provider@example.com", password = "Str0ngPass!23" }, csrf);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Student_IsRefusedTheProviderPortal()
    {
        using var client = _factory.CreateClient();
        await PostWithCsrfAsync(client, "/api/student/auth/register", Registration("student-portal@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(client, "student-portal@example.com")).StatusCode);

        var facility = await client.GetAsync("/api/provider/facility");

        Assert.Equal(HttpStatusCode.Forbidden, facility.StatusCode);
    }

    [Fact]
    public async Task Provider_IsRefusedTheStudentPage()
    {
        using var provider = _factory.CreateClient();
        var csrf = await CsrfTokenAsync(provider);
        await PostJsonAsync(provider, "/api/provider/auth/register", new
        {
            fullName = "مسؤول المعمل",
            email = "provider-not-on-student-page@example.com",
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = "معمل الاختبار المركزي",
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
            specialtyIds = new[] { 1 }
        }, csrf);
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(provider, "provider-not-on-student-page@example.com", "provider")).StatusCode);

        var me = await provider.GetAsync("/api/student/auth/me");

        Assert.Equal(HttpStatusCode.Forbidden, me.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutASession_Answers401()
    {
        using var client = _factory.CreateClient();

        var me = await client.GetAsync("/api/student/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task StudentProfile_DoesNotExposeContactDetails()
    {
        using var student = _factory.CreateClient();
        var created = await PostWithCsrfAsync(student, "/api/student/auth/register", Registration("student-private@example.com"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(student, "student-private@example.com")).StatusCode);
        var studentId = (await JsonAsync(await student.GetAsync("/api/student/auth/me"))).GetProperty("userId").GetInt32();

        using var viewer = _factory.CreateClient();
        var viewerCsrf = await CsrfTokenAsync(viewer);
        await PostJsonAsync(viewer, "/api/provider/auth/register", new
        {
            fullName = "مسؤول المعمل",
            email = "viewer-of-profile@example.com",
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = "معمل الاختبار المركزي",
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
            specialtyIds = new[] { 1 }
        }, viewerCsrf);
        Assert.Equal(HttpStatusCode.OK, (await Api.ConfirmAsync(viewer, "viewer-of-profile@example.com", "provider")).StatusCode);

        var profile = await viewer.GetAsync($"/api/students/{studentId}");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        var body = await profile.Content.ReadAsStringAsync();
        Assert.DoesNotContain("student-private@example.com", body);
        Assert.DoesNotContain("01122334455", body);
        Assert.DoesNotContain("\"email\"", body);
        Assert.DoesNotContain("\"phoneNumber\"", body);
    }

    [Fact]
    public async Task StudentList_IsClosedToAnonymousVisitors()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
