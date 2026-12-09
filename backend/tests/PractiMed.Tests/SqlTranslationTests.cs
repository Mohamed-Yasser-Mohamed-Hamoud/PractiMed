using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;
using PractiMed.Api.Search;

namespace PractiMed.Tests;

/// <summary>
/// Proves that the Arabic search predicate and the paging translate to SQL instead of being
/// evaluated in memory. ToQueryString() builds the SQL without opening a connection, so this runs
/// with no database server available; it is translation evidence, not a query execution result.
/// </summary>
public class SqlTranslationTests
{
    private static PractiMedDbContext CreateSqlServerContext() =>
        new(new DbContextOptionsBuilder<PractiMedDbContext>()
            .UseSqlServer("Server=localhost;Database=PractiMedDb;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);

    [Fact]
    public void ArabicSearchPredicate_TranslatesToSqlLike()
    {
        using var db = CreateSqlServerContext();
        var predicate = SearchPredicates.Build<Equipment>(
            "أشعة تحاليل",
            e => e.NameAr,
            e => e.DescriptionAr,
            e => e.Specialty.NameAr)!;

        var sql = db.Equipment.Where(predicate).ToQueryString();

        Assert.Contains("LIKE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("أشعة", sql);
    }

    [Fact]
    public void PagedQuery_UsesServerSideOffsetFetch()
    {
        using var db = CreateSqlServerContext();

        var sql = db.Equipment
            .OrderBy(e => e.NameAr)
            .Skip(24)
            .Take(12)
            .ToQueryString();

        Assert.Contains("OFFSET", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FETCH", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NameSortOverBothSources_StaysServerSide()
    {
        using var db = CreateSqlServerContext();

        var sql = db.TrainingOpportunities
            .Select(t => new { t.Id, t.TitleAr })
            .Concat(db.Equipment.Select(e => new { e.Id, TitleAr = e.NameAr }))
            .OrderBy(x => x.TitleAr)
            .Skip(0)
            .Take(12)
            .ToQueryString();

        Assert.Contains("UNION ALL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ORDER BY", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OFFSET", sql, StringComparison.OrdinalIgnoreCase);
    }
}
