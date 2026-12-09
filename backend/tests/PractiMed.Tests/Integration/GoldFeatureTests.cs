using System.Net.Http.Json;
using System.Net;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The Gold features themselves: articles with an admin review, the analytics counters and their
/// dedupe, promoted training, and the promoted block in search (labelled, capped at two, page one).
/// </summary>
public class GoldFeatureTests : IClassFixture<AdminApiFactory>
{
    private readonly AdminApiFactory _factory;

    public GoldFeatureTests(AdminApiFactory factory) => _factory = factory;

    private async Task<(HttpClient Provider, int FacilityId, string Name)> GoldProviderAsync(string label)
    {
        var name = $"منشأة {label} {Guid.NewGuid():N}";
        var (client, facilityId) = await Api.ProviderAsync(_factory, $"{label}-{Guid.NewGuid():N}@example.com", name);

        using var admin = await Api.SuperAdminAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await Api.ApproveAsync(admin, facilityId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.GoldAsync(admin, facilityId)).StatusCode);

        return (client, facilityId, name);
    }

    private static object Article(string title) => new
    {
        titleAr = title,
        summaryAr = "ملخص تجريبي للمقال يشرح المحتوى العلمي المقدم من المنشأة بشكل موجز وواضح للقارئ.",
        bodyAr = new string('ن', 150) + " نص المقال التجريبي الذي يشرح تفاصيل الخدمة والتدريب داخل المنشأة."
    };

    [Fact]
    public async Task AFreeProvider_CannotCreateArticles()
    {
        var (provider, _) = await Api.ProviderAsync(_factory, $"free-article-{Guid.NewGuid():N}@example.com", "منشأة مجانية");

        var response = await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/articles",
            Article("مقال في الباقة المجانية"), csrfPath: "/api/provider/auth/csrf");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ArticleWorkflow_DraftThenReviewThenPublished()
    {
        var (provider, _, _) = await GoldProviderAsync("مقالات");
        using var admin = await Api.SuperAdminAsync(_factory);

        var created = await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/articles",
            Article("كيف تختار تدريبك العملي الأول"), csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var article = await Api.JsonAsync(created);
        var id = article.GetProperty("id").GetInt32();
        var slug = article.GetProperty("slug").GetString()!;
        Assert.Equal("Draft", article.GetProperty("status").GetString());

        var submitted = await Api.SendAsync(provider, HttpMethod.Post, $"/api/provider/articles/{id}/submit", null,
            csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        Assert.Equal("PendingReview", (await Api.JsonAsync(submitted)).GetProperty("status").GetString());

        // Not public until an admin publishes it.
        Assert.Equal(HttpStatusCode.NotFound, (await _factory.CreateClient().GetAsync($"/api/articles/{slug}")).StatusCode);

        var published = await Api.SendAsync(admin, HttpMethod.Post, $"/api/admin/articles/{id}/review",
            new { decision = "Publish" });
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        Assert.Equal("Published", (await Api.JsonAsync(published)).GetProperty("status").GetString());

        var publicArticle = await _factory.CreateClient().GetAsync($"/api/articles/{slug}");
        Assert.Equal(HttpStatusCode.OK, publicArticle.StatusCode);
        var body = await Api.JsonAsync(publicArticle);
        Assert.Equal("كيف تختار تدريبك العملي الأول", body.GetProperty("titleAr").GetString());

        var list = await Api.JsonAsync(await _factory.CreateClient().GetAsync("/api/articles"));
        Assert.Contains(list.GetProperty("items").EnumerateArray(), a => a.GetProperty("slug").GetString() == slug);

        // Deleting a published article stays blocked: it is public content.
        var delete = await Api.SendAsync(provider, HttpMethod.Delete, $"/api/provider/articles/{id}", null,
            csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);

        // An active Gold provider may revise a published article. The edit returns it to draft, so
        // the new text leaves the public site until a reviewer publishes it again.
        var edit = await Api.SendAsync(provider, HttpMethod.Put, $"/api/provider/articles/{id}",
            Article("تعديل مقال منشور بعد النشر"), csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal("Draft", (await Api.JsonAsync(edit)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _factory.CreateClient().GetAsync($"/api/articles/{slug}")).StatusCode);
    }

    [Fact]
    public async Task ARejectedArticle_ShowsTheReasonAndReturnsToDraftWhenEdited()
    {
        var (provider, _, _) = await GoldProviderAsync("مرفوض");
        using var admin = await Api.SuperAdminAsync(_factory);

        var created = await Api.JsonAsync(await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/articles",
            Article("مقال سيتم رفضه"), csrfPath: "/api/provider/auth/csrf"));
        var id = created.GetProperty("id").GetInt32();

        await Api.SendAsync(provider, HttpMethod.Post, $"/api/provider/articles/{id}/submit", null,
            csrfPath: "/api/provider/auth/csrf");

        var rejected = await Api.SendAsync(admin, HttpMethod.Post, $"/api/admin/articles/{id}/review",
            new { decision = "Reject", reason = "المحتوى يحتاج مصادر علمية." });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var rejectedBody = await Api.JsonAsync(rejected);
        Assert.Equal("Rejected", rejectedBody.GetProperty("status").GetString());
        Assert.Equal("المحتوى يحتاج مصادر علمية.", rejectedBody.GetProperty("rejectionReason").GetString());

        var edit = await Api.SendAsync(provider, HttpMethod.Put, $"/api/provider/articles/{id}",
            Article("مقال سيتم رفضه بعد التعديل"), csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var edited = await Api.JsonAsync(edit);
        Assert.Equal("Draft", edited.GetProperty("status").GetString());
        Assert.Equal(string.Empty, edited.GetProperty("rejectionReason").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task APublishedArticle_StaysPublicAfterThePlanExpires()
    {
        var (provider, facilityId, _) = await GoldProviderAsync("انتهاء");
        using var admin = await Api.SuperAdminAsync(_factory);

        var created = await Api.JsonAsync(await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/articles",
            Article("مقال يبقى بعد انتهاء الباقة"), csrfPath: "/api/provider/auth/csrf"));
        var id = created.GetProperty("id").GetInt32();
        var slug = created.GetProperty("slug").GetString()!;

        await Api.SendAsync(provider, HttpMethod.Post, $"/api/provider/articles/{id}/submit", null, csrfPath: "/api/provider/auth/csrf");
        await Api.SendAsync(admin, HttpMethod.Post, $"/api/admin/articles/{id}/review", new { decision = "Publish" });

        // Expire the plan now.
        Assert.Equal(HttpStatusCode.OK, (await Api.FreeAsync(admin, facilityId)).StatusCode);

        var publicArticle = await _factory.CreateClient().GetAsync($"/api/articles/{slug}");
        Assert.Equal(HttpStatusCode.OK, publicArticle.StatusCode);

        var newArticle = await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/articles",
            Article("مقال جديد بعد الانتهاء"), csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.Forbidden, newArticle.StatusCode);

        var providerArticles = await Api.JsonAsync(await provider.GetAsync("/api/provider/articles"));
        Assert.Contains(providerArticles.EnumerateArray(), a => a.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task Analytics_CountsOncePerVisitorPerDayAndExcludesTheOwner()
    {
        var (provider, facilityId, _) = await GoldProviderAsync("تحليلات");
        using var visitor = _factory.CreateClient();

        var first = await visitor.PostAsJsonAsync("/api/metrics", new { facilityId, metric = 1 });
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        // A refresh is the same visitor on the same day: no second row.
        await visitor.PostAsJsonAsync("/api/metrics", new { facilityId, metric = 1 });

        // The provider looking at their own page is not a visit.
        await provider.PostAsJsonAsync("/api/metrics", new { facilityId, metric = 1 });

        var analytics = await Api.JsonAsync(await provider.GetAsync("/api/provider/analytics?range=7"));
        var profile = analytics.GetProperty("metrics").EnumerateArray()
            .First(m => m.GetProperty("metric").GetInt32() == 1);

        Assert.Equal(1, profile.GetProperty("last7Days").GetInt32());
        Assert.Equal(1, profile.GetProperty("last30Days").GetInt32());
        Assert.Equal(1, profile.GetProperty("lifetime").GetInt32());

        // A different metric is counted separately.
        await visitor.PostAsJsonAsync("/api/metrics", new { facilityId, metric = 4 });
        var after = await Api.JsonAsync(await provider.GetAsync("/api/provider/analytics?range=all"));
        var phone = after.GetProperty("metrics").EnumerateArray()
            .First(m => m.GetProperty("metric").GetInt32() == 4);
        Assert.Equal(1, phone.GetProperty("last7Days").GetInt32());
    }

    [Fact]
    public async Task Analytics_AreDroppedForAFreeFacility()
    {
        var name = $"منشأة مجانية للتحليلات {Guid.NewGuid():N}";
        var (provider, facilityId) = await Api.ProviderAsync(_factory, $"free-metrics-{Guid.NewGuid():N}@example.com", name);
        using var admin = await Api.SuperAdminAsync(_factory);
        await Api.ApproveAsync(admin, facilityId);

        using var visitor = _factory.CreateClient();
        await visitor.PostAsJsonAsync("/api/metrics", new { facilityId, metric = 1 });

        var analytics = await Api.JsonAsync(await provider.GetAsync("/api/provider/analytics?range=all"));
        var profile = analytics.GetProperty("metrics").EnumerateArray()
            .First(m => m.GetProperty("metric").GetInt32() == 1);
        Assert.Equal(0, profile.GetProperty("lifetime").GetInt32());
    }

    [Fact]
    public async Task SearchAppearances_AreRecordedForThePromotedBlock()
    {
        var (provider, facilityId, name) = await GoldProviderAsync("ظهور");
        using var visitor = _factory.CreateClient();

        await visitor.GetAsync($"/api/search?q={Uri.EscapeDataString(name)}");

        var analytics = await Api.JsonAsync(await provider.GetAsync("/api/provider/analytics?range=7"));
        var appearances = analytics.GetProperty("metrics").EnumerateArray()
            .First(m => m.GetProperty("metric").GetInt32() == 6);
        Assert.True(appearances.GetProperty("last7Days").GetInt32() >= 1);
    }

    [Fact]
    public async Task PromotedTraining_IsCappedAtThreeAndLabelled()
    {
        var (provider, _, _) = await GoldProviderAsync("ترويج");

        var ids = new List<int>();
        for (var i = 1; i <= 4; i++)
        {
            var created = await Api.SendAsync(provider, HttpMethod.Post, "/api/provider/training", new
            {
                titleAr = $"تدريب ترقية رقم {i} للاختبار",
                descriptionAr = "وصف تدريب تجريبي يشرح المحتوى والمدة وطريقة الحضور داخل المنشأة.",
                specialtyId = 1,
                isAvailable = true,
                isSupervised = true
            }, csrfPath: "/api/provider/auth/csrf");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            ids.Add((await Api.JsonAsync(created)).GetProperty("id").GetInt32());
        }

        for (var i = 0; i < 3; i++)
        {
            var promote = await Api.SendAsync(provider, HttpMethod.Put, $"/api/provider/training/{ids[i]}/promotion",
                new { isPromoted = true }, csrfPath: "/api/provider/auth/csrf");
            Assert.Equal(HttpStatusCode.OK, promote.StatusCode);
        }

        var fourth = await Api.SendAsync(provider, HttpMethod.Put, $"/api/provider/training/{ids[3]}/promotion",
            new { isPromoted = true }, csrfPath: "/api/provider/auth/csrf");
        Assert.Equal(HttpStatusCode.Conflict, fourth.StatusCode);

        var search = await Api.JsonAsync(await _factory.CreateClient()
            .GetAsync($"/api/search?q={Uri.EscapeDataString("ترقية")}&type=training"));
        var searchItems = search.GetProperty("items").EnumerateArray().ToList();
        var item = searchItems.FirstOrDefault(i => i.GetProperty("id").GetInt32() == ids[0]);
        Assert.True(item.ValueKind != System.Text.Json.JsonValueKind.Undefined,
            $"promoted training {ids[0]} missing from search payload: {search}");
        Assert.True(item.GetProperty("isPromoted").GetBoolean());
        Assert.True(item.GetProperty("isGold").GetBoolean());
    }

    [Fact]
    public async Task ThePromotedBlock_IsTwoItemsOnPageOneOnly()
    {
        using var admin = await Api.SuperAdminAsync(_factory);

        var goldIds = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var (_, facilityId) = await Api.ProviderAsync(_factory,
                $"featured-{Guid.NewGuid():N}@example.com", $"منشأة مميزة {i} {Guid.NewGuid():N}", new[] { 1 });
            await Api.ApproveAsync(admin, facilityId);
            Assert.Equal(HttpStatusCode.OK, (await Api.GoldAsync(admin, facilityId)).StatusCode);
            goldIds.Add(facilityId);
        }

        var page1 = await Api.JsonAsync(await _factory.CreateClient().GetAsync("/api/search?page=1"));
        var featured1 = page1.GetProperty("featured").EnumerateArray().ToList();
        Assert.Equal(2, featured1.Count);
        Assert.All(featured1, f => Assert.Equal("إعلان", f.GetProperty("labelAr").GetString()));

        // The organic count does not include the promoted block.
        var items = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.DoesNotContain(items, i => featured1.Any(f => f.GetProperty("id").GetInt32() == i.GetProperty("facilityId").GetInt32() && i.GetProperty("itemType").GetString() == "facility"));

        var page2 = await Api.JsonAsync(await _factory.CreateClient().GetAsync("/api/search?page=2"));
        Assert.Empty(page2.GetProperty("featured").EnumerateArray());
    }
}
