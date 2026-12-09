using System.Text;

namespace PractiMed.Api.Search;

/// <summary>
/// Arabic-aware handling of user supplied search terms.
/// The query text is normalised (diacritics, tatweel, letter forms, Arabic-Indic digits) and every
/// token is then expanded into the spellings the same word can take inside stored data, so that
/// "مستشفي" finds "مستشفى", "اشعه" finds "أشعة", and "تحاليل" finds "تَحَالِيل".
/// The definite article is stripped as well, so "الأجهزة" finds "أجهزة" and "المعامل" finds "معمل".
/// Expansion is bounded (at most 8 spellings per token) so the generated SQL stays small.
/// </summary>
public static class ArabicSearch
{
    public const int MaxTermLength = 80;
    public const int MaxTokens = 8;
    public const int MaxVariantsPerToken = 8;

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
    public static IReadOnlyList<string> ExpandVariants(string normalizedToken)
    {
        if (string.IsNullOrEmpty(normalizedToken))
        {
            return Array.Empty<string>();
        }

        // Every base form is expanded, and the expansions are interleaved so a short variant budget
        // cannot drop one form entirely (the article-stripped stem is as important as the raw token).
        var groups = BaseForms(normalizedToken)
            .Select(ExpandOne)
            .Where(group => group.Count > 0)
            .ToList();

        var variants = new List<string>();
        for (var round = 0; variants.Count < MaxVariantsPerToken; round++)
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

                if (variants.Count >= MaxVariantsPerToken)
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

    /// <summary>
    /// The forms worth searching for one token: the token, the same word without its definite
    /// article (ال / وال / بال / كال / فال / لل), and the singular/plural counterparts of both.
    /// Matching is by substring, so a form without the article also matches stored text that has it,
    /// which covers both directions: "الأجهزة" finds "أجهزة", and "اجهزة" still finds "الأجهزة".
    /// </summary>
    private static List<string> BaseForms(string token)
    {
        var forms = new List<string> { token };

        var stem = StripArticle(token);
        if (!string.Equals(stem, token, StringComparison.Ordinal) && stem.Length >= 3)
        {
            forms.Add(stem);
        }

        foreach (var form in forms.ToArray())
        {
            foreach (var counterpart in PluralCounterparts(form))
            {
                if (!forms.Contains(counterpart, StringComparer.Ordinal))
                {
                    forms.Add(counterpart);
                }
            }
        }

        return forms;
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

    /// <summary>The spelling axes that apply to a single word form.</summary>
    private static List<string> ExpandOne(string form)
    {
        var variants = new List<string> { form };

        // Axis 1: the letter alef has four written forms in Arabic.
        var alefIndex = form.IndexOf('ا');
        if (alefIndex >= 0)
        {
            variants = ExpandAt(variants, alefIndex, AlefForms);
        }

        // Axis 2: a word may end in ه or ة, and in ي or ى.
        var last = form[^1];
        if (last == 'ه')
        {
            variants = ExpandAt(variants, form.Length - 1, new[] { 'ه', 'ة' });
        }
        else if (last == 'ي')
        {
            variants = ExpandAt(variants, form.Length - 1, new[] { 'ي', 'ى' });
        }

        // Axis 3: hamza carriers, only while there is room left. The yeh carrier is never taken from
        // the final letter, because that position already carries the ي/ى variants above.
        variants = ExpandHamzaCarrier(variants, 'و', 'ؤ', allowFinal: true);
        variants = ExpandHamzaCarrier(variants, 'ي', 'ئ', allowFinal: false);

        return variants.Distinct(StringComparer.Ordinal).ToList();
    }

    private static List<string> ExpandHamzaCarrier(List<string> variants, char plain, char withHamza, bool allowFinal)
    {
        if (variants.Count * 2 > MaxVariantsPerToken)
        {
            return variants;
        }

        var sample = variants[0];
        var searchable = allowFinal ? sample.Length : sample.Length - 1;
        if (searchable <= 0)
        {
            return variants;
        }

        var index = sample.IndexOf(plain, 0, searchable);
        if (index < 0)
        {
            return variants;
        }

        return ExpandAt(variants, index, new[] { plain, withHamza });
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
