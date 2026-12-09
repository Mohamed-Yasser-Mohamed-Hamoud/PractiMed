using System.Globalization;
using System.Net;
using System.Text.Json;

namespace PractiMed.Tests.Integration;

/// <summary>
/// sort=name must order the training and equipment sources together, alphabetically for Arabic, and
/// the Arabic search must find each spelling in the query list. These run against the in-memory
/// provider, so they prove the application logic and the HTTP contract, not SQL Server behaviour.
/// </summary>
public class SearchSortAndArabicTests : IClassFixture<ApiFactory>
{
    private static readonly StringComparer ArabicOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("ar-EG"), ignoreCase: true);

    private readonly HttpClient _client;

    public SearchSortAndArabicTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await _client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"{url} returned {(int)response.StatusCode}: {(body.Length > 400 ? body[..400] : body)}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static List<string> Titles(JsonElement root) =>
        root.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("titleAr").GetString() ?? string.Empty)
            .ToList();

    [Theory]
    [InlineData("all")]
    [InlineData("equipment")]
    [InlineData("training")]
    public async Task SortByName_Returns200AndData(string type)
    {
        var root = await GetJsonAsync($"/api/search?type={type}&sort=name&pageSize=50");

        Assert.True(root.GetProperty("totalCount").GetInt32() > 0, $"type={type} returned no rows");
        Assert.NotEmpty(Titles(root));
    }

    [Theory]
    [InlineData("all")]
    [InlineData("equipment")]
    [InlineData("training")]
    public async Task SortByName_IsAlphabeticalForArabic(string type)
    {
        var root = await GetJsonAsync($"/api/search?type={type}&sort=name&pageSize=50");
        var titles = Titles(root);

        Assert.True(titles.Count > 1, $"type={type} returned {titles.Count} row(s), nothing to order");
        var expected = titles.OrderBy(title => title, ArabicOrder).ToList();
        Assert.Equal(expected, titles);
    }

    [Fact]
    public async Task SortByName_OrdersAcrossBothSources()
    {
        var root = await GetJsonAsync("/api/search?type=all&sort=name&pageSize=50");
        var types = root.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("itemType").GetString())
            .Distinct()
            .ToList();

        Assert.Contains("equipment", types);
        Assert.Contains("training", types);
    }

    [Theory]
    // The two failure shapes from the defect report: the hamza carrier inside the word, and a long
    // word with the definite article that also needs its ta-marbuta form.
    [InlineData("الجزيئية", 2)]
    [InlineData("جزيئية", 2)]
    [InlineData("جزيئة", 2)]
    [InlineData("الجزيئي", 2)]
    [InlineData("جزئي", 2)]
    [InlineData("الجزييه", 2)]
    [InlineData("جزيء", 2)]
    [InlineData("الكيمياء الإكلينيكية", 2)]
    [InlineData("الاكلينيكيه", 2)]
    [InlineData("اكلينيكيه", 2)]
    [InlineData("إكلينيكية", 2)]
    // Already passing before the change; kept so the wider variant set cannot regress them.
    [InlineData("الأجهزة", 7)]
    [InlineData("المعامل", 9)]
    [InlineData("تحاليل الدم", 3)]
    [InlineData("أمراض الدم", 2)]
    [InlineData("PCR", 2)]
    public async Task ArabicSearch_ReturnsTheExpectedRowCount(string query, int expected)
    {
        var root = await GetJsonAsync("/api/search?pageSize=50&q=" + Uri.EscapeDataString(query));

        Assert.Equal(expected, root.GetProperty("totalCount").GetInt32());
    }
}
