namespace PractiMed.Api.Services;

/// <summary>
/// The phrase that closes an account. It is the only lock left once the password is gone, so it is
/// matched on the whole string: the word the Arabic interface asks for, or DELETE typed in
/// capitals, whichever language the person was reading. Trimming forgives a stray space; nothing else.
/// </summary>
public static class DeleteConfirmation
{
    public const string Arabic = "حذف";
    public const string English = "DELETE";

    public static bool Matches(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed))
        {
            return false;
        }

        var value = typed.Trim();
        return string.Equals(value, Arabic, StringComparison.Ordinal) ||
               string.Equals(value, English, StringComparison.OrdinalIgnoreCase);
    }
}
