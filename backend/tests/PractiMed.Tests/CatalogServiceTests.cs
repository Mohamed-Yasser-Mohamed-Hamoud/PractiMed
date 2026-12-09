using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Tests;

public class CatalogServiceTests
{
    private static async Task<PractiMedDbContext> CreateSeededDbAsync()
    {
        var options = new DbContextOptionsBuilder<PractiMedDbContext>()
            .UseInMemoryDatabase(databaseName: $"PractiMedTest_{Guid.NewGuid()}")
            .Options;

        var db = new PractiMedDbContext(options);
        await DbInitializer.SeedAsync(db);
        return db;
    }

    [Fact]
    public async Task SeedAsync_SeedsAll27EgyptianGovernorates()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));

        var govs = await service.GetGovernoratesAsync();

        Assert.Equal(27, govs.Count);
        Assert.Contains(govs, g => g.NameAr == "القاهرة");
        Assert.Contains(govs, g => g.NameAr == "الجيزة");
        Assert.Contains(govs, g => g.NameAr == "أسوان");
        Assert.Contains(govs, g => g.NameAr == "الوادي الجديد");
    }

    [Fact]
    public async Task SeedAsync_SeedsPrivateFacilitiesOnly_NoGovernmentInstitutions()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));

        var types = await service.GetFacilityTypesAsync();

        Assert.Equal(2, types.Count);
        Assert.Contains(types, t => t.Code == "PrivateLab");
        Assert.Contains(types, t => t.Code == "PrivateHospital");
        Assert.DoesNotContain(types, t => t.Code.Contains("Gov", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SearchAsync_FiltersByTypeKeywordAndGovernorate()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));
        var giza = (await service.GetGovernoratesAsync()).First(g => g.NameAr == "الجيزة");

        var result = await service.SearchAsync(new UnifiedSearchQueryParams
        {
            Type = "training",
            Q = "PCR",
            GovernorateId = giza.Id,
            Page = 1,
            PageSize = 10
        });

        Assert.Single(result.Items);
        Assert.Equal("training", result.Items[0].ItemType);
        Assert.Contains("PCR", result.Items[0].TitleAr);
        Assert.Equal("الجيزة", result.Items[0].GovernorateNameAr);
    }

    [Fact]
    public async Task GetEquipmentAsync_FiltersByCategoryAndSupervised()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));
        var categories = await service.GetEquipmentCategoriesAsync();
        var chemCat = categories.First(c => c.Slug == "chemistry-analyzers");

        var result = await service.GetEquipmentAsync(new EquipmentQueryParams
        {
            CategoryId = chemCat.Id,
            SupervisedOnly = true,
            Page = 1,
            PageSize = 10
        });

        Assert.NotEmpty(result.Items);
        Assert.All(result.Items, item =>
        {
            Assert.Equal(chemCat.Id, item.CategoryId);
            Assert.True(item.IsSupervised);
        });
    }

    [Fact]
    public async Task GetEquipmentAndTrainingAndFacility_ReturnsNullForUnknownIds()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));

        Assert.Null(await service.GetEquipmentByIdAsync(99999));
        Assert.Null(await service.GetTrainingByIdAsync(99999));
        Assert.Null(await service.GetFacilityByIdAsync(99999));
    }

    [Fact]
    public async Task SearchAsync_PaginationWorksCorrectly()
    {
        await using var db = await CreateSeededDbAsync();
        var service = new CatalogService(db, new MemoryCache(new MemoryCacheOptions()));

        var page1 = await service.SearchAsync(new UnifiedSearchQueryParams { Page = 1, PageSize = 4 });
        var page2 = await service.SearchAsync(new UnifiedSearchQueryParams { Page = 2, PageSize = 4 });

        Assert.True(page1.TotalCount >= 10);
        Assert.Equal(4, page1.Items.Count);
        Assert.NotEmpty(page2.Items);
        Assert.True(page1.TotalPages >= 3);
    }

    [Fact]
    public void Dtos_ContainNoPriceOrPaymentProperties()
    {
        var dtoTypes = new[]
        {
            typeof(FacilitySummaryDto),
            typeof(FacilityDetailDto),
            typeof(EquipmentSummaryDto),
            typeof(EquipmentDetailDto),
            typeof(TrainingSummaryDto),
            typeof(TrainingDetailDto),
            typeof(SearchResultItemDto)
        };

        var forbiddenTerms = new[] { "Price", "Cost", "Fee", "Amount", "Currency", "Payment", "Subscription" };

        foreach (var type in dtoTypes)
        {
            var propNames = type.GetProperties().Select(p => p.Name).ToList();
            foreach (var term in forbiddenTerms)
            {
                Assert.DoesNotContain(propNames, n => n.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
        }
    }
}
