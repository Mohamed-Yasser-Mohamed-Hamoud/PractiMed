using System.Text;

namespace PractiMed.Api.Search;

/// <summary>
/// Arabic-aware handling of user supplied search terms.
/// The query text is normalised (diacritics, tatweel, letter forms, Arabic-Indic digits) and every
/// token is then expanded into the spellings the same word can take inside stored data, so that
/// "مستشفي" finds "مستشفى", "اشعه" finds "أشعة", and "تحاليل" finds "تَحَالِيل".
/// The definite article is stripped as well, so "الأجهزة" finds "أجهزة" and "المعامل" finds "معمل".
/// Expansion is bounded so the generated SQL stays small: the cap is a hard ceiling, and the
/// caller can ask for fewer spellings when the query has many tokens or many searched fields.
/// </summary>
public static class ArabicSearch
{
    public const int MaxTermLength = 80;
    public const int MaxTokens = 8;
    public const int MaxVariantsPerToken = 24;

    private static readonly char[] AlefForms = { 'ا', 'أ', 'إ', 'آ' };

    /// <summary>Splits a raw query into normalised, de-duplicated tokens (bounded in count and length).</summary>
    public static IReadOnlyList<string> Tokenize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Array.Empty<string>();
        }

        var normalized = Normalize(raw);
        if (normalized.Length == 0)
        {
            return Array.Empty<string>();
        }

        if (normalized.Length > MaxTermLength)
        {
            normalized = normalized[..MaxTermLength];
        }

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .Take(MaxTokens)
            .ToArray();
    }

    /// <summary>Normalises text: drops diacritics/tatweel, unifies letter forms and digits, collapses spaces.</summary>
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(raw.Length);
        var lastWasSpace = true;

        foreach (var ch in raw)
        {
            var mapped = MapChar(ch);
            if (mapped == '\0')
            {
                continue;
            }

            if (mapped == ' ')
            {
                if (!lastWasSpace)
                {
                    builder.Append(' ');
                    lastWasSpace = true;
                }

                continue;
            }

            builder.Append(mapped);
            lastWasSpace = false;
        }

        return builder.ToString().Trim();
    }

    /// <summary>Returns the stored spellings a normalised token may appear as (always includes the token itself).</summary>
    public static IReadOnlyList<string> ExpandVariants(string normalizedToken) =>
        ExpandVariants(normalizedToken, MaxVariantsPerToken);

    /// <summary>
    /// Same, with an explicit budget so a query with many tokens and many searched fields cannot
    /// generate more LIKE terms than the database will accept.
    /// </summary>
    public static IReadOnlyList<string> ExpandVariants(string normalizedToken, int maxVariants)
    {
        if (string.IsNullOrEmpty(normalizedToken) || maxVariants < 1)
        {
            return Array.Empty<string>();
        }

        // Groups are interleaved round by round, so a small budget spreads across every base form
        // instead of being eaten by the first one.
        var groups = new List<List<string>>();

        var stem = StripArticle(normalizedToken);
        var hasArticle = !string.Equals(stem, normalizedToken, StringComparison.Ordinal) && stem.Length >= 3;

        if (hasArticle)
        {
            // The bare stem carries the full spelling expansion: because matching is by substring it
            // also covers the article form, so the article form itself is searched literally only.
            groups.Add(ExpandOne(stem));
            groups.Add(new List<string> { normalizedToken });

            foreach (var counterpart in PluralCounterparts(stem))
            {
                groups.Add(ExpandOne(counterpart));
            }
        }
        else
        {
            groups.Add(ExpandOne(normalizedToken));

            foreach (var counterpart in PluralCounterparts(normalizedToken))
            {
                groups.Add(ExpandOne(counterpart));
            }
        }

        var variants = new List<string>();
        for (var round = 0; variants.Count < maxVariants; round++)
        {
            var addedThisRound = false;
            foreach (var group in groups)
            {
                if (round >= group.Count)
                {
                    continue;
                }

                addedThisRound = true;
                if (!variants.Contains(group[round], StringComparer.Ordinal))
                {
                    variants.Add(group[round]);
                }

                if (variants.Count >= maxVariants)
                {
                    break;
                }
            }

            if (!addedThisRound)
            {
                break;
            }
        }

        return variants;
    }

    /// <summary>Longest prefix first, so "وال" is not mistaken for "و" plus "ال".</summary>
    private static readonly string[] ArticlePrefixes = { "وال", "بال", "كال", "فال", "لل", "ال" };

    private static string StripArticle(string token)
    {
        foreach (var prefix in ArticlePrefixes)
        {
            if (token.Length > prefix.Length + 1 && token.StartsWith(prefix, StringComparison.Ordinal))
            {
                return token[prefix.Length..];
            }
        }

        return token;
    }

    /// <summary>مفاعل and مفعل are the plural and singular of the same word (معامل / معمل).</summary>
    private static IEnumerable<string> PluralCounterparts(string form)
    {
        // Singular to broken plural: insert an alef after the second letter (معمل -> معامل).
        if (form.Length is 4 or 5 && form[0] == 'م' && !form.Contains('ا'))
        {
            yield return string.Concat(form.AsSpan(0, 2), "ا", form.AsSpan(2));
        }

        // Broken plural to singular: drop the alef after the first letter (معامل -> معمل).
        if (form.Length is 5 or 6 && form[0] == 'م' && form[2] == 'ا')
        {
            yield return string.Concat(form.AsSpan(0, 2), form.AsSpan(3));
        }
    }

    /// <summary>
    /// The spellings of one word form, most useful first: the form itself, then every single-letter
    /// change (final ه/ة or ي/ى, each alef, each hamza carrier), then the final-letter change applied
    /// on top of those. Single changes come before combinations so a tight variant budget keeps the
    /// forms that actually occur in stored text.
    /// </summary>
    private static List<string> ExpandOne(string form)
    {
        var variants = new List<string> { form };
        var singles = new List<string>();

        var last = form[^1];
        var finalReplacements = last switch
        {
            'ه' => new[] { 'ه', 'ة' },
            'ي' => new[] { 'ي', 'ى' },
            _ => Array.Empty<char>()
        };

        if (finalReplacements.Length > 0)
        {
            singles.AddRange(ReplaceAt(form, form.Length - 1, finalReplacements));
        }

        for (var i = 0; i < form.Length; i++)
        {
            if (form[i] == 'ا')
            {
                singles.AddRange(ReplaceAt(form, i, AlefForms));
            }
        }

        // A word can carry the hamza on any و or ي, not only on the first one: الجزيئية carries it
        // on the third letter. The final letter is left to the ه/ة and ي/ى axis above.
        for (var i = 0; i < form.Length; i++)
        {
            if (form[i] == 'و')
            {
                singles.AddRange(ReplaceAt(form, i, new[] { 'و', 'ؤ' }));
            }
            else if (form[i] == 'ي' && i < form.Length - 1)
            {
                singles.AddRange(ReplaceAt(form, i, new[] { 'ي', 'ئ' }));
            }
        }

        foreach (var single in singles)
        {
            if (!variants.Contains(single, StringComparer.Ordinal))
            {
                variants.Add(single);
            }
        }

        if (finalReplacements.Length == 0)
        {
            return variants;
        }

        // Second level: the final-letter change on top of each single change, so a form that needs
        // both (إكلينيكية: alef form plus ة) is still generated inside a small budget.
        foreach (var single in singles.ToArray())
        {
            if (single[^1] != last)
            {
                continue;
            }

            foreach (var variant in ReplaceAt(single, single.Length - 1, finalReplacements))
            {
                if (!variants.Contains(variant, StringComparer.Ordinal))
                {
                    variants.Add(variant);
                }
            }
        }

        // Third level: the hamza carrier itself is written loosely in practice. جزيئة is the same
        // word as جزيئية (the ي after the carrier is often dropped), and جزئي carries the carrier one
        // letter earlier than جزيئي. One inserted or swapped letter covers both, then the final-letter
        // axis is applied once more on the result (الجزييه needs carrier, insertion and ة together).
        var loose = new List<string>();
        foreach (var variant in variants.ToArray())
        {
            for (var k = 0; k < variant.Length; k++)
            {
                if (variant[k] != 'ئ')
                {
                    continue;
                }

                if (k < variant.Length - 1)
                {
                    loose.Add(variant.Insert(k + 1, "ي"));
                    loose.Add(Swap(variant, k, k + 1));
                }

                if (k > 0)
                {
                    loose.Add(Swap(variant, k, k - 1));
                }
            }
        }

        foreach (var variant in loose)
        {
            if (!variants.Contains(variant, StringComparer.Ordinal))
            {
                variants.Add(variant);
            }
        }

        if (finalReplacements.Length > 0)
        {
            foreach (var variant in loose)
            {
                if (variant[^1] != last)
                {
                    continue;
                }

                foreach (var closing in ReplaceAt(variant, variant.Length - 1, finalReplacements))
                {
                    if (!variants.Contains(closing, StringComparer.Ordinal))
                    {
                        variants.Add(closing);
                    }
                }
            }
        }

        return variants;
    }

    /// <summary>Returns the form with the letters at two positions exchanged.</summary>
    private static string Swap(string form, int first, int second)
    {
        var chars = form.ToCharArray();
        (chars[first], chars[second]) = (chars[second], chars[first]);
        return new string(chars);
    }

    /// <summary>Returns the form with the letter at <paramref name="index"/> replaced by each option.</summary>
    private static IEnumerable<string> ReplaceAt(string form, int index, char[] replacements)
    {
        foreach (var replacement in replacements)
        {
            yield return string.Concat(form.AsSpan(0, index), replacement.ToString(), form.AsSpan(index + 1));
        }
    }

    private static List<string> ExpandAt(List<string> source, int index, char[] replacements)
    {
        var result = new List<string>(source.Count * replacements.Length);
        foreach (var value in source)
        {
            foreach (var replacement in replacements)
            {
                result.Add(string.Concat(value.AsSpan(0, index), replacement.ToString(), value.AsSpan(index + 1)));
            }
        }

        return result;
    }

    private static char MapChar(char ch)
    {
        // Diacritics (harakat), Quranic marks, superscript alef and tatweel carry no search meaning.
        if ((ch >= '\u064B' && ch <= '\u065F') ||
            ch == '\u0670' ||
            (ch >= '\u06D6' && ch <= '\u06ED') ||
            ch == '\u0640')
        {
            return '\0';
        }

        switch (ch)
        {
            case 'أ':
            case 'إ':
            case 'آ':
            case 'ٱ':
                return 'ا';
            case 'ة':
            case 'ۀ':
                return 'ه';
            case 'ى':
                return 'ي';
            case 'ؤ':
                return 'و';
            case 'ئ':
                return 'ي';
            case 'ء':
                return '\0';
        }

        // Arabic-Indic and extended Arabic-Indic digits become ASCII digits.
        if (ch >= '\u0660' && ch <= '\u0669')
        {
            return (char)('0' + (ch - '\u0660'));
        }

        if (ch >= '\u06F0' && ch <= '\u06F9')
        {
            return (char)('0' + (ch - '\u06F0'));
        }

        if (char.IsLetterOrDigit(ch))
        {
            return ch;
        }

        return ' ';
    }
}
