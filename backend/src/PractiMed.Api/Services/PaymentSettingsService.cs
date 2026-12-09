using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;
using PractiMed.Api.Payments;

namespace PractiMed.Api.Services;

/// <summary>
/// Reads and writes the payment settings. Every value is stored as text in one table, and a value
/// that is missing or unreadable reads as null, so a broken row hides the flow instead of showing a
/// wrong price.
/// </summary>
public class PaymentSettingsService
{
    private readonly PractiMedDbContext _db;

    public PaymentSettingsService(PractiMedDbContext db) => _db = db;

    public async Task<PaymentSettings> ReadAsync(CancellationToken ct)
    {
        var rows = await _db.PlatformSettings.AsNoTracking()
            .Where(s => s.Key == PaymentSettingKeys.GoldPrice
                     || s.Key == PaymentSettingKeys.WalletNumber
                     || s.Key == PaymentSettingKeys.WalletHolder
                     || s.Key == PaymentSettingKeys.GoldDays)
            .ToListAsync(ct);

        string? Value(string key) => rows.FirstOrDefault(r => r.Key == key)?.Value;

        decimal? price = null;
        if (decimal.TryParse(Value(PaymentSettingKeys.GoldPrice), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedPrice) && parsedPrice > 0m)
        {
            price = Math.Round(parsedPrice, 2);
        }

        var days = PaymentSettings.DefaultDurationDays;
        if (int.TryParse(Value(PaymentSettingKeys.GoldDays), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedDays)
            && parsedDays is >= 1 and <= 3650)
        {
            days = parsedDays;
        }

        var wallet = Value(PaymentSettingKeys.WalletNumber)?.Trim();
        var holder = Value(PaymentSettingKeys.WalletHolder)?.Trim();
        DateTime? updatedAt = rows.Count == 0 ? null : rows.Max(r => r.UpdatedAt);

        return new PaymentSettings(
            price,
            PaymentSettings.DefaultCurrency,
            string.IsNullOrWhiteSpace(wallet) ? null : wallet,
            string.IsNullOrWhiteSpace(holder) ? null : holder,
            days,
            updatedAt);
    }

    /// <summary>Upserts the four values. A null price or wallet clears the setting back to unset.</summary>
    public async Task<PaymentSettings> WriteAsync(decimal? price, string? walletNumber, string? walletHolder, int? days, string? actorEmail, CancellationToken ct)
    {
        await UpsertAsync(PaymentSettingKeys.GoldPrice, price is null or <= 0m ? string.Empty : Math.Round(price.Value, 2).ToString(CultureInfo.InvariantCulture), actorEmail, ct);
        await UpsertAsync(PaymentSettingKeys.WalletNumber, walletNumber?.Trim() ?? string.Empty, actorEmail, ct);
        await UpsertAsync(PaymentSettingKeys.WalletHolder, walletHolder?.Trim() ?? string.Empty, actorEmail, ct);
        await UpsertAsync(PaymentSettingKeys.GoldDays, (days ?? PaymentSettings.DefaultDurationDays).ToString(CultureInfo.InvariantCulture), actorEmail, ct);
        await _db.SaveChangesAsync(ct);
        return await ReadAsync(ct);
    }

    private async Task UpsertAsync(string key, string value, string? actorEmail, CancellationToken ct)
    {
        var row = await _db.PlatformSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (row is null)
        {
            _db.PlatformSettings.Add(new PlatformSetting
            {
                Key = key,
                Value = value,
                UpdatedAt = DateTime.UtcNow,
                UpdatedByEmail = actorEmail
            });
            return;
        }

        row.Value = value;
        row.UpdatedAt = DateTime.UtcNow;
        row.UpdatedByEmail = actorEmail;
    }
}
