using PractiMed.Api.Search;

namespace PractiMed.Tests;

public class ArabicSearchTests
{
    [Theory]
    [InlineData("مُسْتَشْفَى", "مستشفي")]
    [InlineData("أَشِعَّة", "اشعه")]
    [InlineData("إدارة", "اداره")]
    [InlineData("آلة", "اله")]
    [InlineData("مستشفى", "مستشفي")]
    [InlineData("معمل ـ الدلتا!", "معمل الدلتا")]
    [InlineData("  تحاليل    طبية  ", "تحاليل طبيه")]
    [InlineData("٢٠٢٥", "2025")]
    [InlineData("PCR-Test", "PCR Test")]
    public void Normalize_UnifiesLetterFormsAndDropsDiacritics(string input, string expected)
    {
        Assert.Equal(expected, ArabicSearch.Normalize(input));
    }

    [Fact]
    public void Normalize_EmptyInput_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, ArabicSearch.Normalize(null));
        Assert.Equal(string.Empty, ArabicSearch.Normalize("   "));
    }

    [Fact]
    public void Tokenize_IsBoundedAndDeduplicated()
    {
        var many = string.Join(' ', Enumerable.Range(0, 20).Select(i => $"كلمة{i}"));
        var tokens = ArabicSearch.Tokenize(many);

        Assert.Equal(ArabicSearch.MaxTokens, tokens.Count);
        Assert.Equal(tokens.Count, tokens.Distinct().Count());

        var single = ArabicSearch.Tokenize(new string('ا', 200));
        Assert.Single(single);
        Assert.True(single[0].Length <= ArabicSearch.MaxTermLength);
    }

    [Fact]
    public void Tokenize_SplitsOnPunctuationAndWhitespace()
    {
        var tokens = ArabicSearch.Tokenize("معمل, الشفاء; المركزي");

        Assert.Equal(new[] { "معمل", "الشفا", "المركزي" }, tokens.ToArray());
    }

    [Theory]
    [InlineData("مستشفي", "مستشفى")]
    [InlineData("اشعه", "أشعة")]
    [InlineData("اداره", "إدارة")]
    [InlineData("تحاليل", "تَحَالِيل")]
    public void ExpandVariants_CoversTheSpellingsUsedInStoredData(string typed, string stored)
    {
        var variants = ArabicSearch.ExpandVariants(ArabicSearch.Normalize(typed));

        Assert.Contains(ArabicSearch.Normalize(stored), variants);
        Assert.True(variants.Count <= ArabicSearch.MaxVariantsPerToken);
        Assert.Contains(ArabicSearch.Normalize(typed), variants);
    }

    [Fact]
    public void ExpandVariants_StaysBoundedForAmbiguousWords()
    {
        var variants = ArabicSearch.ExpandVariants(ArabicSearch.Normalize("أآإاةىؤئ"));

        Assert.True(variants.Count <= ArabicSearch.MaxVariantsPerToken);
        Assert.Equal(variants.Count, variants.Distinct().Count());
    }
}
