using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PractiMed.Api.Data;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The emailed-code gate on a new account: signing up creates the row but opens nothing, the code
/// that arrives is the only way in, a wrong code is refused, an expired one is refused, and asking
/// for a second code is throttled. The mailbox is the test one, so no mail leaves the machine.
/// </summary>
public class EmailVerificationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public EmailVerificationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ASignUpWithoutTheCode_CannotSignIn()
    {
        using var client = _factory.CreateClient();
        var email = "closed-until-code@example.com";

        var register = await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/register", StudentAuthTests.Registration(email));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/login", new { email, password = "Str0ngPass!23" });

        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        var body = await login.Content.ReadAsStringAsync();
        Assert.Contains("لم يُفعَّل", body);
        Assert.Contains("emailVerification", body);
    }

    [Fact]
    public async Task AWrongCode_IsRefused_AndTheRightOneOpensTheAccount()
    {
        using var client = _factory.CreateClient();
        var email = "wrong-then-right@example.com";

        await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/register", StudentAuthTests.Registration(email));

        var wrong = await Api.ConfirmAsync(client, email); // the mailed code
        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);

        // A second account, this time typing a code that was never mailed.
        using var other = _factory.CreateClient();
        var otherEmail = "refuses-a-wrong-code@example.com";
        await StudentAuthTests.PostWithCsrfAsync(
            other, "/api/student/auth/register", StudentAuthTests.Registration(otherEmail));

        var refused = await PostCodeAsync(other, otherEmail, "000000");
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/student/auth/me")).StatusCode);

        var accepted = await Api.ConfirmAsync(other, otherEmail);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/student/auth/me")).StatusCode);
    }

    [Fact]
    public async Task AnExpiredCode_IsRefused()
    {
        using var client = _factory.CreateClient();
        var email = "expired-code@example.com";

        await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/register", StudentAuthTests.Registration(email));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
            var row = await db.AccountConfirmations
                .FirstAsync(c => c.User!.Email == email);
            row.CodeExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        var refused = await Api.ConfirmAsync(client, email);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("انتهت", await refused.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ASecondCode_IsRefusedWithinTheMinute()
    {
        using var client = _factory.CreateClient();
        var email = "resend-too-soon@example.com";

        await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/register", StudentAuthTests.Registration(email));

        var csrf = await StudentAuthTests.CsrfTokenAsync(client);
        var resend = await StudentAuthTests.PostJsonAsync(
            client, "/api/student/auth/resend-code", new { email }, csrf);

        Assert.Equal(HttpStatusCode.TooManyRequests, resend.StatusCode);
        Assert.Contains("انتظر", await resend.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AProviderSignUp_WaitsForItsCodeToo()
    {
        using var client = _factory.CreateClient();
        var email = "provider-waits@example.com";

        var register = await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/provider/auth/register", ProviderRegistration(email));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/provider/auth/login", new { email, password = "Str0ngPass!23" });
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);

        var verify = await Api.ConfirmAsync(client, email, "provider");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/provider/auth/me")).StatusCode);
    }

    private static async Task<HttpResponseMessage> PostCodeAsync(HttpClient client, string email, string code)
    {
        var csrf = await StudentAuthTests.CsrfTokenAsync(client);
        return await StudentAuthTests.PostJsonAsync(
            client, "/api/student/auth/verify-code", new { email, code }, csrf);
    }

    private static object ProviderRegistration(string email) => new
    {
        fullName = "مسؤول منشأة الاختبار",
        email,
        password = "Str0ngPass!23",
        confirmPassword = "Str0ngPass!23",
        facilityNameAr = "معمل انتظار الكود",
        facilityTypeId = 1,
        governorateId = 1,
        cityArea = "المحلة الكبرى",
        address = "شارع الاختبار ١٢",
        descriptionAr = "منشأة طبية للاختبار الآلي، تقدم خدمات تشخيصية وتدريبية معتمدة.",
        specialtyIds = new[] { 1 }
    };
}
