using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Tests;

/// <summary>
/// Service-level search behaviour. These run on the EF Core in-memory provider, so they prove the
/// search logic and the filtering semantics. They are not a substitute for a run against SQL Server.
/// </summary>
public class SearchBehaviorTests
{
    private static async Task<CatalogService> CreateServiceAsync()
    {
        var options = new DbContextOptionsBuilder<PractiMedDbContext>()
            .UseInMemoryDatabase(databaseName: $"PractiMedSearch_{Guid.NewGuid()}")
            .Options;

        var db = new PractiMedDbContext(options);
        await DbInitializer.SeedAsync(db);
        return new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public async Task Search_FindsHospitalsWhenTheUserTypesYehInsteadOfAlefMaqsura()
    {
        var service = await CreateServiceAsync();

        var typedWithYeh = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "مستشفي", PageSize = 50 });
        var storedSpelling = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "مستشفى", PageSize = 50 });

        Assert.NotEmpty(typedWithYeh.Items);
        Assert.Equal(storedSpelling.TotalCount, typedWithYeh.TotalCount);
        Assert.All(typedWithYeh.Items, item => Assert.Contains("مستشفى", item.FacilityNameAr));
    }

    [Fact]
    public async Task Search_IgnoresDiacriticsAndTatweel()
    {
        var service = await CreateServiceAsync();

        var plain = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "معمل", PageSize = 50 });
        var decorated = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "مَعْمَل", PageSize = 50 });
        var withTatweel = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "معـــمل", PageSize = 50 });

        Assert.NotEmpty(plain.Items);
        Assert.Equal(plain.TotalCount, decorated.TotalCount);
        Assert.Equal(plain.TotalCount, withTatweel.TotalCount);
    }

    [Fact]
    public async Task Search_RequiresEveryTokenToMatch()
    {
        var service = await CreateServiceAsync();

        var broad = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "معمل", PageSize = 50 });
        var narrow = await service.SearchAsync(new UnifiedSearchQueryParams { Q = "معمل الشفاء", PageSize = 50 });

        Assert.True(broad.TotalCount > narrow.TotalCount);
        Assert.NotEmpty(narrow.Items);
        Assert.All(narrow.Items, item => Assert.Contains("الشفاء", item.FacilityNameAr));
    }

    [Fact]
    public async Task Search_ClampsAnOutOfRangePageToTheLastPage()
    {
        var service = await CreateServiceAsync();

        var result = await service.SearchAsync(new UnifiedSearchQueryParams { Page = 9999, PageSize = 2 });

        Assert.True(result.TotalPages > 0);
        Assert.Equal(result.TotalPages, result.Page);
        Assert.NotEmpty(result.Items);
    }

    // Ordering over the union of both sources is translated to SQL (see SqlTranslationTests);
    // the in-memory provider cannot translate a set operation that follows a projection, so the
    // ordering behaviour is checked here on a single source.
    [Fact]
    public async Task Search_SortByNameReturnsOrderedTitles()
    {
        var service = await CreateServiceAsync();

        var result = await service.SearchAsync(new UnifiedSearchQueryParams
        {
            Type = "training",
            Sort = "name",
            PageSize = 50
        });

        Assert.NotEmpty(result.Items);
        var titles = result.Items.Select(i => i.TitleAr).ToList();
        var sorted = titles.OrderBy(t => t).ToList();
        Assert.Equal(sorted, titles);
    }

    [Fact]
    public async Task Search_SortByNamePagesOnTheServerSide()
    {
        var service = await CreateServiceAsync();

        var firstPage = await service.SearchAsync(new UnifiedSearchQueryParams
        {
            Type = "equipment",
            Sort = "name",
            Page = 1,
            PageSize = 2
        });
        var secondPage = await service.SearchAsync(new UnifiedSearchQueryParams
        {
            Type = "equipment",
            Sort = "name",
            Page = 2,
            PageSize = 2
        });

        Assert.Equal(2, firstPage.Items.Count);
        Assert.Empty(firstPage.Items.Select(i => i.Id).Intersect(secondPage.Items.Select(i => i.Id)));
        Assert.True(string.CompareOrdinal(firstPage.Items[0].TitleAr, secondPage.Items[0].TitleAr) < 0);
    }

    [Fact]
    public async Task Search_UnknownSortFallsBackToTheDefaultOrder()
    {
        var service = await CreateServiceAsync();

        var unknown = await service.SearchAsync(new UnifiedSearchQueryParams { Sort = "drop-table", PageSize = 50 });
        var fallback = await service.SearchAsync(new UnifiedSearchQueryParams { PageSize = 50 });

        Assert.Equal(fallback.Items.Select(i => i.Id), unknown.Items.Select(i => i.Id));
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(-5, 12)]
    [InlineData(999, 50)]
    [InlineData(7, 7)]
    public void PageSize_IsBoundedToTheDocumentedRange(int requested, int expected)
    {
        var query = new UnifiedSearchQueryParams { PageSize = requested };

        Assert.Equal(expected, query.PageSize);
    }

    [Fact]
    public async Task FacilitySearch_MatchesTheFacilityTypeName()
    {
        var service = await CreateServiceAsync();

        var hospitals = await service.GetFacilitiesAsync(new FacilityQueryParams { Q = "مستشفى خاص", PageSize = 50 });

        Assert.NotEmpty(hospitals.Items);
        Assert.All(hospitals.Items, f => Assert.Equal("PrivateHospital", f.FacilityTypeCode));
    }

    [Fact]
    public async Task EquipmentSearch_MatchesCapabilitiesText()
    {
        var service = await CreateServiceAsync();

        var byCapability = await service.GetEquipmentAsync(new EquipmentQueryParams { Q = "الطرد المركزي", PageSize = 50 });

        Assert.NotEmpty(byCapability.Items);
        Assert.All(byCapability.Items, e =>
            Assert.True(
                e.NameAr.Contains("الطرد المركزي") || e.CategoryNameAr.Contains("الطرد المركزي"),
                $"Unexpected match: {e.NameAr} / {e.CategoryNameAr}"));
    }

    [Fact]
    public async Task FacilityList_ClampsAnOutOfRangePage()
    {
        var service = await CreateServiceAsync();

        var result = await service.GetFacilitiesAsync(new FacilityQueryParams { Page = 500, PageSize = 2 });

        Assert.True(result.TotalPages > 0);
        Assert.Equal(result.TotalPages, result.Page);
        Assert.NotEmpty(result.Items);
    }
}
