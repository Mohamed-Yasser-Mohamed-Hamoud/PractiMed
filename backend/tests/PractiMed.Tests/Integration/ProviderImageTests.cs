using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Image upload through the real pipeline against the filesystem store pointed at a temporary folder:
/// a genuine PNG is stored and served back anonymously, a non-image is refused, and another provider
/// cannot attach an image to equipment that is not theirs. In-memory store for the rows.
/// </summary>
public class ProviderImageTests : IClassFixture<ApiFactory>
{
    // 1x1 PNG.
    private const string OnePixelPng =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    private readonly WebApplicationFactory<Program> _factory;

    public ProviderImageTests(ApiFactory factory)
    {
        var root = Path.Combine(Path.GetTempPath(), "practimed-uploads-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Uploads:Store", "FileSystem");
            builder.UseSetting("Uploads:Root", root);
        });
    }

    private static async Task<string> CsrfAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/provider/auth/csrf");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString()!;
    }

    private async Task<HttpClient> SignedInAsync(string email, string facilityName)
    {
        var client = _factory.CreateClient();
        var body = new
        {
            fullName = "مسؤول الصور",
            email,
            password = "Str0ngPass!23",
            confirmPassword = "Str0ngPass!23",
            facilityNameAr = facilityName,
            facilityTypeId = 1,
            governorateId = 1,
            cityArea = "المحلة الكبرى",
            address = "شارع الصور ٣",
            descriptionAr = "منشأة لاختبار رفع الصور في بوابة مقدمي الخدمة بكل تفاصيلها.",
            phoneNumber = "01000000000",
            contactEmail = email,
            website = (string?)null,
            specialtyIds = new[] { 1 }
        };

        var register = new HttpRequestMessage(HttpMethod.Post, "/api/provider/auth/register")
        {
            Content = JsonContent.Create(body)
        };
        register.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(client));
        var response = await client.SendAsync(register);
        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException($"registration failed: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }

        // The account opens with the mailed code; the rest of the test works through the portal.
        var verify = await Api.ConfirmAsync(client, email, "provider");
        if (verify.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"verification failed: {verify.StatusCode} {await verify.Content.ReadAsStringAsync()}");
        }

        return client;
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string url, byte[] bytes, string fileName, string contentType)
    {
        var form = new MultipartFormDataContent();
        var part = new ByteArrayContent(bytes);
        part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(part, "file", fileName);
        form.Add(new StringContent("صورة اختبار"), "altText");

        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        request.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(client));
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task APngIsStoredAndServedBackAnonymously()
    {
        using var client = await SignedInAsync("img-owner@example.com", "معمل الصور");
        var status = JsonDocument.Parse(await (await client.GetAsync("/api/provider/images/status")).Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("filesystem", status.GetProperty("store").GetString());
        Assert.True(status.GetProperty("writable").GetBoolean(), status.GetProperty("detail").GetString());

        var upload = await UploadAsync(client, "/api/provider/facility/images",
            Convert.FromBase64String(OnePixelPng), "one.png", "image/png");
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var payload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()).RootElement;
        var url = payload.GetProperty("imageUrl").GetString()!;
        Assert.StartsWith("/api/images/", url);
        Assert.EndsWith(".png", url);

        // Pending facility: the owner previews their own upload, nobody else can see it.
        using var anonymous = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(url)).StatusCode);

        var preview = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal("image/png", preview.Content.Headers.ContentType?.MediaType);
        Assert.Contains("no-store", preview.Headers.CacheControl?.ToString() ?? string.Empty);
        Assert.DoesNotContain("public", preview.Headers.CacheControl?.ToString() ?? string.Empty);
        Assert.NotEmpty(await preview.Content.ReadAsByteArrayAsync());

        // Approve the facility the way the (out-of-scope) admin side would, then the image is public.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PractiMed.Api.Data.PractiMedDbContext>();
            var facility = await db.Facilities.FirstAsync(f => f.OwnerUserId != null && f.NameAr == "معمل الصور");
            facility.ApprovalStatus = "Approved";
            facility.IsActive = true;
            await db.SaveChangesAsync();
        }

        var publicView = await anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, publicView.StatusCode);
        Assert.Contains("public", publicView.Headers.CacheControl?.ToString() ?? string.Empty);

        // Deactivating hides it again even though it stays approved.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PractiMed.Api.Data.PractiMedDbContext>();
            var facility = await db.Facilities.FirstAsync(f => f.OwnerUserId != null && f.NameAr == "معمل الصور");
            facility.IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task ANonImageIsRefused()
    {
        using var client = await SignedInAsync("img-text@example.com", "معمل ملفات");
        var upload = await UploadAsync(client, "/api/provider/facility/images",
            Encoding.UTF8.GetBytes("this is not an image at all"), "notes.png", "image/png");
        Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
    }

    [Fact]
    public async Task ANobodyCannotAttachToSomeoneElsesEquipmentAndAnonymousIsRejected()
    {
        using var owner = await SignedInAsync("img-equip-owner@example.com", "معمل أجهزة");
        var created = new HttpRequestMessage(HttpMethod.Post, "/api/provider/equipment")
        {
            Content = JsonContent.Create(new
            {
                nameAr = "جهاز التصوير",
                nameEn = (string?)null,
                descriptionAr = "جهاز لاختبار رفع الصور على المعدات في البوابة الإلكترونية.",
                categoryId = 1,
                specialtyId = 1,
                isAvailable = true,
                isSupervised = true,
                supervisionInfoAr = "إشراف",
                usageRequirementsAr = "تدريب",
                capabilitiesText = (string?)null,
                applicationsText = (string?)null
            })
        };
        created.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(owner));
        var equipment = await owner.SendAsync(created);
        Assert.Equal(HttpStatusCode.Created, equipment.StatusCode);
        var equipmentId = JsonDocument.Parse(await equipment.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        using var stranger = await SignedInAsync("img-stranger@example.com", "معمل آخر");
        var attempt = await UploadAsync(stranger, $"/api/provider/equipment/{equipmentId}/images",
            Convert.FromBase64String(OnePixelPng), "one.png", "image/png");
        Assert.Equal(HttpStatusCode.NotFound, attempt.StatusCode);

        using var anonymous = _factory.CreateClient();
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Convert.FromBase64String(OnePixelPng)), "file", "one.png");
        var anon = await anonymous.PostAsync("/api/provider/facility/images", form);
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);
    }

    // 8x6 JPEG and 8x6 lossy WebP, generated for this test.
    private const string TinyJpeg = "/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYyLjI4LjEwMwD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABMAAEBAAAAAAAAAAAAAAAAAAAABgEBAQAAAAAAAAAAAAAAAAAABgcQAQAAAAAAAAAAAAAAAAAAAAARAQAAAAAAAAAAAAAAAAAAAAD/wAARCAAGAAgDASIAAhEAAxEA/9oADAMBAAIRAxEAPwCLAE1/f//Z";
    private const string TinyWebp = "UklGRjgAAABXRUJQVlA4ICwAAACQAQCdASoIAAYAAgA0JaACdLoAA5gA/vmTb/+QH/+QH/+QH/8gP+IXeyAwAA==";
    // A PNG whose IHDR claims 20000x20000: the header reader must refuse it before it is stored.
    private const string OversizedPng = "iVBORw0KGgoAAAANSUhEUgAATiAAAE4gCAIAAAAAAAAA";

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public async Task EachSupportedFormatIsAccepted(string format)
    {
        var (bytes, fileName, contentType) = format switch
        {
            "png" => (Convert.FromBase64String(OnePixelPng), "one.png", "image/png"),
            "jpeg" => (Convert.FromBase64String(TinyJpeg), "tiny.jpg", "image/jpeg"),
            _ => (Convert.FromBase64String(TinyWebp), "tiny.webp", "image/webp")
        };

        using var client = await SignedInAsync($"img-dim-{format}@example.com", $"معمل صيغة {format}");
        var upload = await UploadAsync(client, "/api/provider/facility/images", bytes, fileName, contentType);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var url = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()).RootElement.GetProperty("imageUrl").GetString()!;
        Assert.EndsWith(format == "jpeg" ? ".jpg" : "." + format, url);
    }

    [Fact]
    public async Task AnOversizedCanvasIsRejected()
    {
        using var client = await SignedInAsync("img-dim-huge@example.com", "معمل صورة ضخمة");
        var upload = await UploadAsync(client, "/api/provider/facility/images",
            Convert.FromBase64String(OversizedPng), "huge.png", "image/png");
        Assert.Equal(HttpStatusCode.BadRequest, upload.StatusCode);
        var body = await upload.Content.ReadAsStringAsync();
        Assert.Contains("أبعاد الصورة كبيرة جداً", body);
    }
}
