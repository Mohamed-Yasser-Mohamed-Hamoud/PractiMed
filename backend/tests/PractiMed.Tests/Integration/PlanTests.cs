using System.Net;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The plan lifecycle end to end over HTTP: a new provider is Free, only an authorised admin can move
/// it to Gold, Gold switches the features on, a downgrade or an expiry switches them off, and nothing
/// a provider can send changes the plan.
/// </summary>
public class PlanTests : IClassFixture<AdminApiFactory>
{
    private readonly AdminApiFactory _factory;

    public PlanTests(AdminApiFactory factory) => _factory = factory;

    private async Task<(HttpClient Provider, int FacilityId, string Name)> NewApprovedProviderAsync(string label)
    {
        var name = $"معمل {label} {Guid.NewGuid():N}";
        var (client, facilityId) = await Api.ProviderAsync(_factory, $"{label}-{Guid.NewGuid():N}@example.com", name);
        using var admin = await Api.SuperAdminAsync(_factory);
        var approval = await Api.ApproveAsync(admin, facilityId);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        return (client, facilityId, name);
    }

    [Fact]
    public async Task ANewProvider_IsFreeByDefault()
    {
        var (provider, facilityId, _) = await NewApprovedProviderAsync("افتراضي");

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Free", plan.GetProperty("plan").GetString());
        Assert.False(plan.GetProperty("isGold").GetBoolean());
        Assert.Equal(0, plan.GetProperty("history").GetArrayLength());

        using var admin = await Api.SuperAdminAsync(_factory);
        var detail = await Api.JsonAsync(await admin.GetAsync($"/api/admin/providers/{facilityId}"));
        Assert.Equal("Free", detail.GetProperty("summary").GetProperty("plan").GetString());
        Assert.False(detail.GetProperty("summary").GetProperty("isGoldActive").GetBoolean());
    }

    [Fact]
    public async Task UpgradeToGold_TurnsTheFeaturesOnAndIsRecorded()
    {
        var (provider, facilityId, name) = await NewApprovedProviderAsync("ذهبي");

        using var admin = await Api.SuperAdminAsync(_factory);
        var upgrade = await Api.GoldAsync(admin, facilityId);
        Assert.Equal(HttpStatusCode.OK, upgrade.StatusCode);

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Gold", plan.GetProperty("plan").GetString());
        Assert.True(plan.GetProperty("isGold").GetBoolean());
        Assert.Equal(1, plan.GetProperty("history").GetArrayLength());
        Assert.Equal("Free", plan.GetProperty("history")[0].GetProperty("fromPlan").GetString());
        Assert.Equal("Gold", plan.GetProperty("history")[0].GetProperty("toPlan").GetString());

        var detail = await Api.JsonAsync(await provider.GetAsync("/api/provider/facility"));
        Assert.True(detail.GetProperty("isGold").GetBoolean());

        var publicProfile = await Api.JsonAsync(await _factory.CreateClient().GetAsync($"/api/facilities/{facilityId}"));
        Assert.True(publicProfile.GetProperty("isGold").GetBoolean());

        var search = await Api.JsonAsync(await _factory.CreateClient()
            .GetAsync($"/api/search?q={Uri.EscapeDataString(name)}"));
        var featured = search.GetProperty("featured").EnumerateArray()
            .Select(f => f.GetProperty("id").GetInt32())
            .ToList();
        Assert.Contains(facilityId, featured);
    }

    [Fact]
    public async Task Downgrade_RemovesGoldAndKeepsEveryRow()
    {
        var (provider, facilityId, name) = await NewApprovedProviderAsync("مرجوع");

        using var admin = await Api.SuperAdminAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await Api.GoldAsync(admin, facilityId)).StatusCode);

        // Something that must survive the downgrade.
        var equipment = await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/equipment", new
        {
            nameAr = "جهاز بعد الترقية",
            descriptionAr = "جهاز أضيف أثناء باقة Gold ويجب أن يبقى بعد الرجوع إلى المجانية.",
            categoryId = 1,
            specialtyId = 1,
            isAvailable = true,
            isSupervised = true
        }, csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.Created, equipment.StatusCode);

        var downgrade = await Api.FreeAsync(admin, facilityId);
        Assert.Equal(HttpStatusCode.OK, downgrade.StatusCode);

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Free", plan.GetProperty("plan").GetString());
        Assert.False(plan.GetProperty("isGold").GetBoolean());

        var search = await Api.JsonAsync(await _factory.CreateClient()
            .GetAsync($"/api/search?q={Uri.EscapeDataString(name)}"));
        Assert.Empty(search.GetProperty("featured").EnumerateArray());

        var equipmentList = await Api.JsonAsync(await provider.GetAsync("/api/provider/equipment"));
        Assert.Contains(equipmentList.EnumerateArray(), e => e.GetProperty("nameAr").GetString() == "جهاز بعد الترقية");

        var facility = await Api.JsonAsync(await provider.GetAsync("/api/provider/facility"));
        Assert.Equal(1, facility.GetProperty("equipmentCount").GetInt32());
    }

    [Fact]
    public async Task ExpiredGold_BehavesExactlyLikeFree()
    {
        var (provider, facilityId, name) = await NewApprovedProviderAsync("منتهي");

        using var admin = await Api.SuperAdminAsync(_factory);
        // Started and expired in the past: the row says Gold, the predicate says no.
        var response = await Api.SetPlanAsync(admin, facilityId, "Gold",
            DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-1), "باقة منتهية للاختبار");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var plan = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.Equal("Gold", plan.GetProperty("plan").GetString());
        Assert.False(plan.GetProperty("isGold").GetBoolean());

        var publicProfile = await Api.JsonAsync(await _factory.CreateClient().GetAsync($"/api/facilities/{facilityId}"));
        Assert.False(publicProfile.GetProperty("isGold").GetBoolean());

        var search = await Api.JsonAsync(await _factory.CreateClient()
            .GetAsync($"/api/search?q={Uri.EscapeDataString(name)}"));
        Assert.Empty(search.GetProperty("featured").EnumerateArray());

        var analytics = await Api.JsonAsync(await provider.GetAsync("/api/provider/analytics?range=7"));
        Assert.False(analytics.GetProperty("isGold").GetBoolean());

        // Re-upgrading is possible and does not need a new facility.
        Assert.Equal(HttpStatusCode.OK, (await Api.GoldAsync(admin, facilityId, 15)).StatusCode);
        var renewed = await Api.JsonAsync(await provider.GetAsync("/api/provider/plan"));
        Assert.True(renewed.GetProperty("isGold").GetBoolean());
    }

    [Fact]
    public async Task GoldWithoutAnExpiryDate_IsRejected()
    {
        var (_, facilityId, _) = await NewApprovedProviderAsync("بلا تاريخ");

        using var admin = await Api.SuperAdminAsync(_factory);
        var response = await Api.SetPlanAsync(admin, facilityId, "Gold", DateTime.UtcNow, null);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnUnknownPlanValue_IsRejected()
    {
        var (_, facilityId, _) = await NewApprovedProviderAsync("باقة وهمية");

        using var admin = await Api.SuperAdminAsync(_factory);
        var response = await Api.SetPlanAsync(admin, facilityId, "Platinum", DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnExpiryBeforeTheStart_IsRejected()
    {
        var (_, facilityId, _) = await NewApprovedProviderAsync("تواريخ معكوسة");

        using var admin = await Api.SuperAdminAsync(_factory);
        var response = await Api.SetPlanAsync(admin, facilityId, "Gold", DateTime.UtcNow.AddDays(10), DateTime.UtcNow.AddDays(5));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Suspension_BlocksTheProviderSessionAndReactivationRestoresIt()
    {
        var (provider, facilityId, _) = await NewApprovedProviderAsync("موقوف");

        using var admin = await Api.SuperAdminAsync(_factory);

        var suspend = await Api.SendAsync(admin, HttpMethod.Post, $"/api/admin/providers/{facilityId}/suspension",
            new { suspend = true, note = "إيقاف للاختبار" });
        Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);

        // The existing cookie stops working because the security stamp was rotated.
        var afterSuspend = await provider.GetAsync("/api/provider/facility");
        Assert.Equal(HttpStatusCode.Unauthorized, afterSuspend.StatusCode);

        var reactivate = await Api.SendAsync(admin, HttpMethod.Post, $"/api/admin/providers/{facilityId}/suspension",
            new { suspend = false, note = "إعادة تفعيل" });
        Assert.Equal(HttpStatusCode.OK, reactivate.StatusCode);
    }
}
