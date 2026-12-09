using System.Linq.Expressions;
using PractiMed.Api.Search;

namespace PractiMed.Tests;

public class SearchPredicatesTests
{
    private sealed record Row(string Name, string? Secondary);

    private static readonly Expression<Func<Row, string?>> Name = r => r.Name;
    private static readonly Expression<Func<Row, string?>> Secondary = r => r.Secondary;

    private static List<Row> Filter(string? query, IEnumerable<Row> rows)
    {
        var predicate = SearchPredicates.Build<Row>(query, Name, Secondary);
        return predicate is null ? rows.ToList() : rows.Where(predicate.Compile()).ToList();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ـ")]
    public void Build_ReturnsNullWhenTheQueryHasNoSearchableTokens(string? query)
    {
        Assert.Null(SearchPredicates.Build<Row>(query, Name, Secondary));
    }

    [Fact]
    public void Build_MatchesAllTokensAcrossAnyField()
    {
        var rows = new[]
        {
            new Row("معمل الشفاء المركزي", null),
            new Row("معمل الدلتا", "تحاليل"),
            new Row("مستشفى النيل", null)
        };

        Assert.Single(Filter("معمل الشفاء", rows));
        Assert.Equal(2, Filter("معمل", rows).Count);
        Assert.Single(Filter("تحاليل الدلتا", rows));
        Assert.Empty(Filter("معمل السلام", rows));
    }

    [Fact]
    public void Build_MatchesArabicSpellingVariants()
    {
        var rows = new[]
        {
            new Row("مستشفى النيل التخصصي", null),
            new Row("معمل الدلتا", null)
        };

        Assert.Single(Filter("مستشفي", rows));
        Assert.Single(Filter("مُسْتَشْفَى", rows));
    }

    [Fact]
    public void Build_TreatsNullFieldsAsNoMatchInsteadOfThrowing()
    {
        var rows = new[] { new Row("معمل", null) };

        Assert.Empty(Filter("الشفاء", rows));
        Assert.Single(Filter("معمل", rows));
    }
}
