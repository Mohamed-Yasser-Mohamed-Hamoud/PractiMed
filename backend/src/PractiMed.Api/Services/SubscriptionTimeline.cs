using System.Globalization;
using System.Text.RegularExpressions;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Payments;

namespace PractiMed.Api.Services;

/// <summary>
/// Reads one facility's subscription as a history instead of a single line: each transfer the provider
/// sent, the decision on it, and the activation that followed, with the date of every step. It only
/// reads rows that already exist (the payment requests and the plan-change log), so nothing new is stored.
/// </summary>
public static partial class SubscriptionTimeline
{
    /// <summary>Approval writes this note into the plan log; the number is the payment it came from.</summary>
    [GeneratedRegex(@"دفعة تحويل يدوي #(?<id>\d+)")]
    private static partial Regex ApprovalNotePattern();

    public static IReadOnlyList<SubscriptionGroupDto> Build(
        IEnumerable<PaymentRequest> payments,
        IEnumerable<PlanChangeLog> logs)
    {
        var logList = logs.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id).ToList();
        var byPayment = new Dictionary<int, PlanChangeLog>();
        foreach (var log in logList)
        {
            var match = ApprovalNotePattern().Match(log.Note ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups["id"].Value, out var paymentId))
            {
                byPayment[paymentId] = log;
            }
        }

        var usedLogs = new HashSet<long>();
        var groups = new List<SubscriptionGroupDto>();

        foreach (var payment in payments.OrderByDescending(p => p.SubmittedAt).ThenByDescending(p => p.Id))
        {
            var steps = new List<SubscriptionStepDto>
            {
                new(
                    "تم تقديم الطلب",
                    payment.SubmittedAt,
                    $"{Money(payment.Amount)} {CurrencyWord(payment.Currency)} · المرجع {payment.Reference}")
            };

            if (payment.Status == PaymentStatus.Approved && payment.ReviewedAt is DateTime approvedAt)
            {
                steps.Add(new SubscriptionStepDto(
                    "تمت الموافقة",
                    approvedAt,
                    payment.ActivatedUntil is DateTime until ? $"Gold حتى {until:yyyy-MM-dd}" : null));
            }
            else if (payment.Status == PaymentStatus.Rejected && payment.ReviewedAt is DateTime rejectedAt)
            {
                steps.Add(new SubscriptionStepDto(
                    "تم الرفض",
                    rejectedAt,
                    string.IsNullOrWhiteSpace(payment.RejectionReason) ? null : $"السبب: {payment.RejectionReason}"));
            }

            if (byPayment.TryGetValue(payment.Id, out var activation))
            {
                usedLogs.Add(activation.Id);
                steps.Add(new SubscriptionStepDto("اشتراك اتفتح", activation.CreatedAt, Period(activation)));
            }

            groups.Add(new SubscriptionGroupDto(
                payment.Plan,
                payment.Amount,
                payment.Currency,
                payment.Reference,
                payment.Status,
                steps));
        }

        // Plan changes that no transfer explains: an admin moving the plan by hand.
        foreach (var log in logList.Where(l => !usedLogs.Contains(l.Id)).OrderByDescending(l => l.CreatedAt))
        {
            groups.Add(new SubscriptionGroupDto(
                log.ToPlan,
                null,
                null,
                null,
                "Admin",
                new List<SubscriptionStepDto>
                {
                    new("تغيّرت الباقة", log.CreatedAt, $"{log.FromPlan} ← {log.ToPlan} · {Period(log)}")
                }));
        }

        return groups;
    }

    private static string? Period(PlanChangeLog log)
    {
        if (log.StartsAt is null && log.ExpiresAt is null)
        {
            return null;
        }

        var from = log.StartsAt is DateTime start ? start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "—";
        var to = log.ExpiresAt is DateTime expiry ? expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "—";
        return $"من {from} إلى {to}";
    }

    private static string Money(decimal amount) => amount.ToString("0.##", CultureInfo.InvariantCulture);

    private static string CurrencyWord(string? currency) =>
        string.Equals(currency, "EGP", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(currency)
            ? "جنيه"
            : currency!;
}
