using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PractiMed.Api.Data;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Ownership and authorization for the provider portal: a provider only ever sees and changes their
/// own facility, equipment and training, the anonymous caller is rejected, and the declared specialty
/// set round-trips through registration and the profile. In-memory store: relational behaviour is not
/// exercised here.
/// </summary>
public class ProviderPortalTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ProviderPortalTests(ApiFactory factory) => _factory = factory;

    private static object Registration(string email, string facilityName, int[] specialtyIds) => new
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
        specialtyIds
    };

    private static async Task<string> CsrfAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/provider/auth/csrf");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, object? body, bool withCsrf = true)
    {
        var message = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        if (withCsrf)
        {
            message.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(client));
        }

        return await client.SendAsync(message);
    }

    private async Task<HttpClient> SignedInProviderAsync(string email, string facilityName, int[] specialtyIds)
    {
        var client = _factory.CreateClient();
        var register = await SendAsync(client, HttpMethod.Post, "/api/provider/auth/register",
            Registration(email, facilityName, specialtyIds));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var verify = await Api.ConfirmAsync(client, email, "provider");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        return client;
    }

    private static object Equipment(string name) => new
    {
        nameAr = name,
        nameEn = (string?)null,
        descriptionAr = "جهاز اختبار آلي بمواصفات كاملة للاستخدام في الاختبارات المتكاملة.",
        categoryId = 1,
        specialtyId = 1,
        isAvailable = true,
        isSupervised = true,
        supervisionInfoAr = "إشراف فني مباشر",
        usageRequirementsAr = "تدريب مسبق",
        capabilitiesText = (string?)null,
        applicationsText = (string?)null
    };

    [Theory]
    [InlineData("/api/provider/facility")]
    [InlineData("/api/provider/equipment")]
    [InlineData("/api/provider/training")]
    public async Task Anonymous_IsRejected(string url)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registration_KeepsTheDeclaredSpecialties()
    {
        using var client = await SignedInProviderAsync("portal-spec-owner@example.com", "معمل التخصصات", new[] { 1, 2 });

        var facility = await client.GetAsync("/api/provider/facility");
        Assert.Equal(HttpStatusCode.OK, facility.StatusCode);
        var payload = JsonDocument.Parse(await facility.Content.ReadAsStringAsync()).RootElement;

        var ids = payload.GetProperty("specialties").EnumerateArray()
            .Select(s => s.GetProperty("id").GetInt32())
            .OrderBy(id => id)
            .ToArray();
        Assert.Equal(new[] { 1, 2 }, ids);
        Assert.Equal("Pending", payload.GetProperty("approvalStatus").GetString());
    }

    [Fact]
    public async Task ProfileUpdate_ReplacesTheDeclaredSpecialties()
    {
        using var client = await SignedInProviderAsync("portal-spec-edit@example.com", "معمل تعديل التخصصات", new[] { 1 });

        var body = new
        {
            nameAr = "معمل تعديل التخصصات",
            descriptionAr = "وصف محدّث للمنشأة بعد تعديل التخصصات المعلنة في الملف التعريفي.",
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٥",
            workingHours = "٩ ص - ٥ م",
            supervisionPolicyAr = (string?)null,
            phoneNumber = "01000000001",
            whatsAppNumber = "01000000001",
            email = "portal-spec-edit@example.com",
            website = (string?)null,
            specialtyIds = new[] { 2 }
        };

        var response = await SendAsync(client, HttpMethod.Put, "/api/provider/facility", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var ids = payload.GetProperty("specialties").EnumerateArray()
            .Select(s => s.GetProperty("id").GetInt32()).ToArray();
        Assert.Equal(new[] { 2 }, ids);
    }

    [Fact]
    public async Task Registration_RejectsAnUnknownSpecialty()
    {
        using var client = _factory.CreateClient();
        var response = await SendAsync(client, HttpMethod.Post, "/api/provider/auth/register",
            Registration("portal-bad-spec@example.com", "معمل تخصص خاطئ", new[] { 9999 }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Equipment_IsCreatedForTheSignedInFacility()
    {
        using var client = await SignedInProviderAsync("portal-equip-owner@example.com", "معمل الأجهزة", new[] { 1 });

        var created = await SendAsync(client, HttpMethod.Post, "/api/provider/equipment", Equipment("جهاز المالك"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        var list = await client.GetAsync("/api/provider/equipment");
        var items = JsonDocument.Parse(await list.Content.ReadAsStringAsync()).RootElement;
        Assert.Contains(items.EnumerateArray(), i => i.GetProperty("id").GetInt32() == id);

        var detail = await client.GetAsync($"/api/provider/equipment/{id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
    }

    [Fact]
    public async Task AnotherProvider_CannotReadOrChangeSomeonesEquipment()
    {
        using var owner = await SignedInProviderAsync("portal-owner-a@example.com", "معمل أ", new[] { 1 });
        var created = await SendAsync(owner, HttpMethod.Post, "/api/provider/equipment", Equipment("جهاز المعمل أ"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        using var stranger = await SignedInProviderAsync("portal-owner-b@example.com", "معمل ب", new[] { 1 });

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/provider/equipment/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(stranger, HttpMethod.Put, $"/api/provider/equipment/{id}", Equipment("محاولة تعديل"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(stranger, HttpMethod.Delete, $"/api/provider/equipment/{id}", null)).StatusCode);

        // The owner's row survived the stranger's attempts untouched.
        var ownerView = await owner.GetAsync($"/api/provider/equipment/{id}");
        Assert.Equal(HttpStatusCode.OK, ownerView.StatusCode);
        var name = JsonDocument.Parse(await ownerView.Content.ReadAsStringAsync()).RootElement.GetProperty("nameAr").GetString();
        Assert.Equal("جهاز المعمل أ", name);
    }

    [Fact]
    public async Task AnotherProvider_CannotReadOrChangeSomeonesTraining()
    {
        using var owner = await SignedInProviderAsync("portal-train-owner@example.com", "معمل التدريب", new[] { 1 });
        var body = new
        {
            titleAr = "برنامج تدريبي",
            titleEn = (string?)null,
            descriptionAr = "برنامج تدريبي آلي لاختبار الملكية على فرص التدريب في البوابة.",
            specialtyId = 1,
            learningObjectivesText = (string?)null,
            supervisionDetailsAr = "إشراف مباشر",
            requirementsAr = "لا يوجد",
            durationAr = "٤ أسابيع",
            scheduleAr = (string?)null,
            attendanceModeAr = "حضوري",
            certificateInfoAr = (string?)null,
            isAvailable = true,
            isSupervised = true
        };

        var created = await SendAsync(owner, HttpMethod.Post, "/api/provider/training", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        using var stranger = await SignedInProviderAsync("portal-train-stranger@example.com", "معمل آخر", new[] { 1 });
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/provider/training/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(stranger, HttpMethod.Put, $"/api/provider/training/{id}", body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(stranger, HttpMethod.Delete, $"/api/provider/training/{id}", null)).StatusCode);

        var list = await stranger.GetAsync("/api/provider/training");
        var items = JsonDocument.Parse(await list.Content.ReadAsStringAsync()).RootElement;
        Assert.DoesNotContain(items.EnumerateArray(), i => i.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task AWriteWithoutTheAntiforgeryHeader_IsRejected()
    {
        using var client = await SignedInProviderAsync("portal-csrf-owner@example.com", "معمل الرمز", new[] { 1 });

        var response = await SendAsync(client, HttpMethod.Post, "/api/provider/equipment", Equipment("جهاز بلا رمز"), withCsrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Equipment_OfAPendingFacility_StaysOutOfThePublicCatalog()
    {
        using var client = await SignedInProviderAsync("portal-hidden-owner@example.com", "معمل غير معتمد", new[] { 1 });
        var created = await SendAsync(client, HttpMethod.Post, "/api/provider/equipment", Equipment("جهاز مخفي"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        var facility = JsonDocument.Parse(await (await client.GetAsync("/api/provider/facility")).Content.ReadAsStringAsync()).RootElement;
        var facilityId = facility.GetProperty("id").GetInt32();
        Assert.Equal("Pending", facility.GetProperty("approvalStatus").GetString());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
        var visiblePublicly = await db.Equipment
            .AnyAsync(e => e.Id == id && e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved");
        Assert.False(visiblePublicly, "equipment of a pending facility must not match the public filter");

        var pendingFacility = await db.Facilities.AsNoTracking().FirstAsync(f => f.Id == facilityId);
        Assert.Equal("Pending", pendingFacility.ApprovalStatus);
        Assert.False(pendingFacility.IsDemoData);
    }
}
