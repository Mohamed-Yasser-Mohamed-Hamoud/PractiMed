using System.Linq.Expressions;
using PractiMed.Api.Search;

namespace PractiMed.Tests;

/// <summary>
/// The definite article (ال and its conjunctive forms وال / بال / كال / فال / لل) and the مفاعل/مفعل
/// plural pair, in both directions: article on the query with none in the data, and the other way round.
/// </summary>
public class ArabicSearchArticleTests
{
    private sealed record Row(string Name, string? Secondary);

    private static readonly Expression<Func<Row, string?>> Name = r => r.Name;
    private static readonly Expression<Func<Row, string?>> Secondary = r => r.Secondary;

    private static bool Matches(string query, Row row)
    {
        var predicate = SearchPredicates.Build<Row>(query, Name, Secondary);
        Assert.NotNull(predicate);
        return predicate!.Compile()(row);
    }

    private static IReadOnlyList<string> Variants(string query)
    {
        var token = Assert.Single(ArabicSearch.Tokenize(query));
        return ArabicSearch.ExpandVariants(token);
    }

    [Theory]
    [InlineData("الأجهزة", "اجهزه")]
    [InlineData("والأجهزة", "اجهزه")]
    [InlineData("والاجهزة", "اجهزه")]
    [InlineData("بالأجهزة", "اجهزه")]
    [InlineData("كالاجهزة", "اجهزه")]
    [InlineData("فالاجهزة", "اجهزه")]
    [InlineData("للمعمل", "معمل")]
    [InlineData("المعامل", "معمل")]
    [InlineData("للمعامل", "معمل")]
    [InlineData("اجهزة", "اجهزه")]
    public void ArticleAndPluralForms_ExpandToTheBareStem(string query, string expected)
    {
        Assert.Contains(expected, Variants(query));
    }

    [Fact]
    public void QueryWithArticle_FindsStoredTextWithoutIt()
    {
        Assert.True(Matches("الأجهزة", new Row("أجهزة طبية مستعملة", null)));
        Assert.True(Matches("المعامل", new Row("معمل الدلتا للتحاليل", null)));
    }

    [Fact]
    public void QueryWithoutArticle_FindsStoredTextThatHasIt()
    {
        Assert.True(Matches("اجهزة", new Row("الأجهزة الطبية المتاحة", null)));
        Assert.True(Matches("معمل", new Row("قائمة المعامل المعتمدة", null)));
    }

    [Fact]
    public void TwoTokenQuery_MatchesWhenOnlyOneTokenCarriesTheArticle()
    {
        var row = new Row("أجهزة طبية مستعملة", null);

        Assert.True(Matches("الأجهزة الطبية", row));
        Assert.False(Matches("الأجهزة المخبرية", row));
    }

    [Fact]
    public void TokensWithoutAnArticleAreNotDamaged()
    {
        // Words that merely start with the letters ال must still match themselves.
        Assert.True(Matches("الوان", new Row("ألوان طيفية", null)));
        Assert.True(Matches("البان", new Row("ألبان ومشتقاتها", null)));
    }

    [Fact]
    public void VariantBudget_IsNeverExceeded()
    {
        foreach (var query in new[] { "الأجهزة", "والأجهزة", "المعامل", "للمعامل", "مستشفيات" })
        {
            Assert.True(Variants(query).Count <= ArabicSearch.MaxVariantsPerToken, query);
        }
    }

    [Fact]
    public void StoredTextIsMatchedThroughItsOwnSpellingForms()
    {
        // The stem is searched with the alef/ta-marbuta axes applied, so a stored hamza spelling is found.
        var variants = Variants("الأجهزة");

        Assert.Contains("أجهزه", variants);
        Assert.Contains("اجهزه", variants);
    }
}
