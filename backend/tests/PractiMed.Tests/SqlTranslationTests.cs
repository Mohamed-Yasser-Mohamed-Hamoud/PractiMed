using System.Text.RegularExpressions;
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

    /// <summary>
    /// Cost of the wider variant set: a full eight-token query over three fields. The LIKE terms and
    /// the statement length stay far below what SQL Server accepts, and the generated statement binds
    /// no parameters at all (EF inlines the LIKE constants), so the 2100-parameter ceiling is not in
    /// play. Measured 2026-12-09: 216 LIKE terms, 8,222 characters.
    /// </summary>
    [Fact]
    public void WorstCaseQuery_StaysWithinTheStatementBudget()
    {
        using var db = CreateSqlServerContext();
        var predicate = SearchPredicates.Build<Equipment>(
            "اجهزه معمل تحاليل الدم كيمياء اكلينيكيه جزيئيه تدريب",
            e => e.NameAr,
            e => e.DescriptionAr,
            e => e.Specialty.NameAr)!;

        var sql = db.Equipment.Where(predicate).ToQueryString();
        var likeTerms = Regex.Matches(sql, "LIKE", RegexOptions.IgnoreCase).Count;
        var parameters = Regex.Matches(sql, "@\\w+").Select(m => m.Value).Distinct().Count();

        Assert.True(likeTerms <= 600, $"{likeTerms} LIKE terms");
        Assert.True(sql.Length <= 40000, $"{sql.Length} characters of SQL");
        Assert.True(parameters <= 2100, $"{parameters} parameters");
    }
}
