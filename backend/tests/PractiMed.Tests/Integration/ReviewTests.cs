using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Comments and ratings on student and facility profiles. The rule under test is the one the product
/// owner set: any signed-in account may comment on anyone, more than once; only the author can change
/// or remove a comment, and someone else's comment answers 404 rather than 403.
/// </summary>
public class ReviewTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ReviewTests(ApiFactory factory) => _factory = factory;

    private async Task<(HttpClient Client, int UserId, int FacilityId)> NewProviderAsync(string email)
    {
        var client = _factory.CreateClient();
        var csrf = await StudentAuthTests.CsrfTokenAsync(client);
        var response = await StudentAuthTests.PostJsonAsync(client, "/api/provider/auth/register", new
        {
            fullName = "د. هدى الشافعي",
            email,
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = $"معمل {email}",
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الاختبار ١٢",
            descriptionAr = "معمل تحاليل طبية خاص للاختبار الآلي، يقدم فحوصات روتينية ومتخصصة.",
            specialtyIds = new[] { 1 }
        }, csrf);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var verify = await Api.ConfirmAsync(client, email, "provider");
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var me = await StudentAuthTests.JsonAsync(await client.GetAsync("/api/provider/auth/me"));
        return (client, me.GetProperty("userId").GetInt32(), me.GetProperty("facility").GetProperty("id").GetInt32());
    }

    private async Task<(HttpClient Client, int UserId)> NewStudentAsync(string email)
    {
        var client = _factory.CreateClient();
        var response = await StudentAuthTests.PostWithCsrfAsync(
            client, "/api/student/auth/register", StudentAuthTests.Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var verify = await Api.ConfirmAsync(client, email);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var me = await StudentAuthTests.JsonAsync(await client.GetAsync("/api/student/auth/me"));
        return (client, me.GetProperty("userId").GetInt32());
    }

    private static object Review(string targetType, int targetId, int? rating, string note) =>
        new { targetType, targetId, rating, note };

    [Fact]
    public async Task Facility_CanCommentOnAStudentProfile()
    {
        var (provider, _, _) = await NewProviderAsync("reviewer-a@example.com");
        var (_, studentId) = await NewStudentAsync("reviewed-a@example.com");

        var response = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews",
            Review("Student", studentId, 5, "طالب منظم ومهتم، التزم بكل الجلسات."));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await StudentAuthTests.JsonAsync(response);
        Assert.Equal("Student", created.GetProperty("targetType").GetString());
        Assert.Equal(studentId, created.GetProperty("targetId").GetInt32());
        Assert.Equal(5, created.GetProperty("rating").GetInt32());
        Assert.True(created.GetProperty("canEdit").GetBoolean());
        Assert.Equal("Provider", created.GetProperty("authorRole").GetString());
    }

    [Fact]
    public async Task TheSameAccount_CanCommentMoreThanOnce()
    {
        var (provider, _, _) = await NewProviderAsync("reviewer-twice@example.com");
        var (student, studentId) = await NewStudentAsync("reviewed-twice@example.com");

        var first = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 5, "التزام ممتاز في أول أسبوع."));
        var second = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 3, "يحتاج متابعة في الجزء العملي."));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var me = await StudentAuthTests.JsonAsync(await student.GetAsync("/api/student/auth/me"));
        Assert.Equal(2, me.GetProperty("reviewCount").GetInt32());
        Assert.Equal(4.0, me.GetProperty("averageRating").GetDouble());
        Assert.Equal(2, me.GetProperty("reviews").GetArrayLength());
    }

    [Fact]
    public async Task Student_CanCommentOnAFacilityProfile_AndTheCommentIsPublic()
    {
        var (_, _, facilityId) = await NewProviderAsync("facility-owner@example.com");
        var (student, _) = await NewStudentAsync("commenting-student@example.com");

        var created = await StudentAuthTests.SendWithCsrfAsync(
            student, HttpMethod.Post, "/api/reviews",
            Review("Facility", facilityId, 4, "المعمل منظم والمواعيد محترمة."));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var anonymous = _factory.CreateClient();
        var publicList = await anonymous.GetAsync($"/api/facilities/{facilityId}/reviews");
        Assert.Equal(HttpStatusCode.OK, publicList.StatusCode);

        var payload = await StudentAuthTests.JsonAsync(publicList);
        Assert.Equal(1, payload.GetProperty("reviewCount").GetInt32());
        Assert.Equal(4.0, payload.GetProperty("averageRating").GetDouble());
        Assert.Equal(1, payload.GetProperty("reviews").GetArrayLength());
        Assert.Equal("Student", payload.GetProperty("reviews")[0].GetProperty("authorRole").GetString());
        Assert.False(payload.GetProperty("reviews")[0].GetProperty("canEdit").GetBoolean());
    }

    [Fact]
    public async Task Author_CanEditTheirOwnComment()
    {
        var (provider, _, _) = await NewProviderAsync("editor@example.com");
        var (_, studentId) = await NewStudentAsync("edited-student@example.com");

        var created = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 2, "ملاحظة أولية."));
        var reviewId = (await StudentAuthTests.JsonAsync(created)).GetProperty("id").GetInt32();

        var updated = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Put, $"/api/reviews/{reviewId}", new { rating = 4, note = "تحسن واضح بعد المتابعة." });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var body = await StudentAuthTests.JsonAsync(updated);
        Assert.Equal(4, body.GetProperty("rating").GetInt32());
        Assert.Equal("تحسن واضح بعد المتابعة.", body.GetProperty("note").GetString());
        Assert.Equal(JsonValueKind.String, body.GetProperty("updatedAt").ValueKind);
    }

    [Fact]
    public async Task AnotherFacility_CannotEditOrDeleteACommentItDidNotWrite()
    {
        var (author, _, _) = await NewProviderAsync("author-facility@example.com");
        var (intruder, _, _) = await NewProviderAsync("intruder-facility@example.com");
        var (_, studentId) = await NewStudentAsync("protected-student@example.com");

        var created = await StudentAuthTests.SendWithCsrfAsync(
            author, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 5, "تعليق يخص منشأة واحدة."));
        var reviewId = (await StudentAuthTests.JsonAsync(created)).GetProperty("id").GetInt32();

        var edit = await StudentAuthTests.SendWithCsrfAsync(
            intruder, HttpMethod.Put, $"/api/reviews/{reviewId}", new { rating = 1, note = "محاولة تعديل." });
        var delete = await StudentAuthTests.SendWithCsrfAsync(
            intruder, HttpMethod.Delete, $"/api/reviews/{reviewId}", null);

        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        var stillThere = await StudentAuthTests.JsonAsync(
            await intruder.GetAsync($"/api/students/{studentId}/reviews"));
        Assert.Equal(1, stillThere.GetProperty("reviewCount").GetInt32());
        Assert.Equal("تعليق يخص منشأة واحدة.", stillThere.GetProperty("reviews")[0].GetProperty("note").GetString());
    }

    [Fact]
    public async Task Student_CannotEditOrDeleteACommentLeftOnTheirProfile()
    {
        var (provider, _, _) = await NewProviderAsync("rating-facility@example.com");
        var (student, studentId) = await NewStudentAsync("readonly-student@example.com");

        var created = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 4, "تقييم من المنشأة."));
        var reviewId = (await StudentAuthTests.JsonAsync(created)).GetProperty("id").GetInt32();

        var edit = await StudentAuthTests.SendWithCsrfAsync(
            student, HttpMethod.Put, $"/api/reviews/{reviewId}", new { rating = 5, note = "أحاول تعديله." });
        var delete = await StudentAuthTests.SendWithCsrfAsync(
            student, HttpMethod.Delete, $"/api/reviews/{reviewId}", null);

        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task Author_CanDeleteTheirOwnComment()
    {
        var (provider, _, _) = await NewProviderAsync("deleting-author@example.com");
        var (student, studentId) = await NewStudentAsync("delete-target@example.com");

        var created = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 3, "تعليق سيُحذف."));
        var reviewId = (await StudentAuthTests.JsonAsync(created)).GetProperty("id").GetInt32();

        var deleted = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Delete, $"/api/reviews/{reviewId}", null);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var after = await StudentAuthTests.JsonAsync(await student.GetAsync("/api/student/auth/me"));
        Assert.Equal(0, after.GetProperty("reviewCount").GetInt32());
    }

    [Fact]
    public async Task Mine_ListsTheCommentsThisAccountWrote()
    {
        var (provider, _, _) = await NewProviderAsync("mine-list@example.com");
        var (_, studentId) = await NewStudentAsync("mine-target@example.com");

        await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 5, "تعليق أول."));
        await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 2, "تعليق ثانٍ."));

        var mine = await StudentAuthTests.JsonAsync(await provider.GetAsync("/api/reviews/mine"));

        Assert.Equal(2, mine.GetArrayLength());
        Assert.All(mine.EnumerateArray(), r => Assert.Equal("Student", r.GetProperty("targetType").GetString()));
        Assert.All(mine.EnumerateArray(), r => Assert.True(r.GetProperty("canEdit").GetBoolean()));
    }

    [Fact]
    public async Task Create_WithAnUnknownTarget_Answers404()
    {
        var (provider, _, _) = await NewProviderAsync("unknown-target@example.com");

        var missingStudent = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", 987654, 5, "تعليق على ملف غير موجود."));
        var missingFacility = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Facility", 987654, 5, "تعليق على منشأة غير موجودة."));

        Assert.Equal(HttpStatusCode.NotFound, missingStudent.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingFacility.StatusCode);
    }

    [Fact]
    public async Task Create_WithAnUnknownTargetType_Answers400()
    {
        var (provider, _, _) = await NewProviderAsync("bad-target-type@example.com");

        var response = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Admin", 1, 5, "نوع غير مدعوم."));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Create_WithARatingOutsideOneToFive_Answers400(int rating)
    {
        var (provider, _, _) = await NewProviderAsync($"rating-{rating}-reviewer@example.com");
        var (_, studentId) = await NewStudentAsync($"rating-{rating}-student@example.com");

        var response = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, rating, "تقييم خارج النطاق."));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutAComment_Answers400()
    {
        var (provider, _, _) = await NewProviderAsync("empty-note@example.com");
        var (_, studentId) = await NewStudentAsync("empty-note-student@example.com");

        var response = await StudentAuthTests.SendWithCsrfAsync(
            provider, HttpMethod.Post, "/api/reviews", Review("Student", studentId, 5, ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutTheAntiforgeryHeader_IsRejected()
    {
        var (provider, _, _) = await NewProviderAsync("no-csrf-reviewer@example.com");
        var (_, studentId) = await NewStudentAsync("no-csrf-student@example.com");

        var message = new HttpRequestMessage(HttpMethod.Post, "/api/reviews")
        {
            Content = JsonContent.Create(Review("Student", studentId, 5, "بدون رمز الحماية."))
        };
        var response = await provider.SendAsync(message);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutAnAccount_Answers401()
    {
        using var anonymous = _factory.CreateClient();
        var csrf = await StudentAuthTests.CsrfTokenAsync(anonymous);

        var response = await StudentAuthTests.PostJsonAsync(
            anonymous, "/api/reviews", Review("Student", 1, 5, "زائر غير مسجل."), csrf);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FacilityReviewList_ForAnUnknownFacility_Answers404()
    {
        using var anonymous = _factory.CreateClient();

        var response = await anonymous.GetAsync("/api/facilities/987654/reviews");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
