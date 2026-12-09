using System.Net;
using System.Text.RegularExpressions;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Cache headers for build output, images and reference data, and the HTTP status of client routes:
/// a route the Angular app owns is a page, anything else is a 404 even though the shell renders it.
/// </summary>
public class CachingAndRoutingTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CachingAndRoutingTests(ApiFactory factory) => _client = factory.CreateClient();

    [Theory]
    [InlineData("/")]
    [InlineData("/search")]
    [InlineData("/facilities")]
    [InlineData("/equipment/1")]
    [InlineData("/training/1")]
    [InlineData("/provider")]
    [InlineData("/provider/login")]
    [InlineData("/provider/facility")]
    [InlineData("/admin")]
    [InlineData("/admin/providers")]
    [InlineData("/articles")]
    [InlineData("/articles/some-published-article")]
    public async Task ClientRoutes_Answer200WithTheShell(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("app-root", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/not-a-route")]
    [InlineData("/search/extra/segments")]
    [InlineData("/does-not-exist/deeper")]
    public async Task UnknownRoutes_Answer404WithTheArabicShell(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        // The shell is still served, so the Angular 404 page renders for the visitor.
        Assert.Contains("app-root", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HashedBuildOutput_IsCachedForever()
    {
        var html = await _client.GetStringAsync("/");
        var main = Regex.Match(html, @"src=""(main-[A-Za-z0-9_-]+\.js)""").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(main), "no hashed main bundle in the shell");

        var response = await _client.GetAsync("/" + main);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=31536000, immutable", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Images_AreCachedForAWeek()
    {
        var response = await _client.GetAsync("/images/placeholder_generic.svg");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=604800", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task ReferenceData_IsCacheableForFiveMinutes()
    {
        var response = await _client.GetAsync("/api/governorates");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl!.Public);
        Assert.Equal(300, cacheControl.MaxAge?.TotalSeconds);
    }

    [Fact]
    public async Task SearchResponses_AreNotPubliclyCached()
    {
        var response = await _client.GetAsync("/api/search?q=PCR");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.CacheControl?.Public ?? false);
    }
}
