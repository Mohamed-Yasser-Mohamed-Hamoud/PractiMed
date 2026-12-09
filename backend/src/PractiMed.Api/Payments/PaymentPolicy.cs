namespace PractiMed.Api.Payments;

/// <summary>The three states a wallet transfer can be in. Nothing else is ever written.</summary>
public static class PaymentStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static bool IsKnown(string? status) => status is Pending or Approved or Rejected;
}

/// <summary>The setting names, in one place so the admin panel and the provider page cannot drift.</summary>
public static class PaymentSettingKeys
{
    public const string GoldPrice = "payments.gold.price";
    public const string WalletNumber = "payments.wallet.number";
    public const string WalletHolder = "payments.wallet.holder";
    public const string GoldDays = "payments.gold.days";
}

/// <summary>
/// What the provider page and the approval step read. A price or a wallet number that has not been
/// set stays null, and the page then shows the contact line instead of a form: nothing here invents
/// a number, and nothing half-configured is ever shown to a provider.
/// </summary>
public sealed record PaymentSettings(
    decimal? Price,
    string Currency,
    string? WalletNumber,
    string? WalletHolder,
    int DurationDays,
    DateTime? UpdatedAt)
{
    public const string DefaultCurrency = "EGP";
    public const int DefaultDurationDays = 30;

    /// <summary>The flow is only offered once an admin has set both a real price and the wallet number.</summary>
    public bool IsConfigured =>
        Price is > 0m && !string.IsNullOrWhiteSpace(WalletNumber);
}
