using System.Globalization;
using System.Text.RegularExpressions;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Payments;

namespace PractiMed.Api.Services;

/// <summary>
/// Reads one facility's subscription as a history instead of a single line: one row per transfer the
/// provider sent (the date, the plan it moved, the period it covers, the decision) with the steps that
/// led there underneath. It only reads rows that already exist, the payment requests and the plan-change
/// log, so nothing new is stored and the plan before each row is replayed from the log itself.
/// </summary>
public static partial class SubscriptionTimeline
{
    private const string FreePlan = "Free";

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

        // The plan a facility was on at each moment, replayed from the log: a request made while the
        // account was Free moved it from Free, one made while it was Gold renewed Gold.
        var timeline = logList
            .Select(l => (At: l.CreatedAt, Log: (PlanChangeLog?)l, Payment: (PaymentRequest?)null))
            .Concat(payments.Select(p => (At: p.SubmittedAt, Log: (PlanChangeLog?)null, Payment: (PaymentRequest?)p)))
            .OrderBy(e => e.At)
            .ToList();

        var planAt = logList.Count > 0 ? logList[0].FromPlan : FreePlan;
        var planBeforePayment = new Dictionary<int, string>();

        foreach (var entry in timeline)
        {
            if (entry.Log is PlanChangeLog change)
            {
                planAt = change.ToPlan;
            }
            else if (entry.Payment is PaymentRequest payment)
            {
                planBeforePayment[payment.Id] = planAt;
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

            PlanChangeLog? activation = null;
            if (byPayment.TryGetValue(payment.Id, out var found))
            {
                activation = found;
                usedLogs.Add(found.Id);
                steps.Add(new SubscriptionStepDto("اشتراك اتفتح", found.CreatedAt, Period(found)));
            }

            groups.Add(new SubscriptionGroupDto(
                payment.Plan,
                planBeforePayment.TryGetValue(payment.Id, out var from) ? from : FreePlan,
                payment.Plan,
                payment.SubmittedAt,
                activation?.StartsAt ?? payment.ActivatedUntil,
                activation?.ExpiresAt ?? payment.ActivatedUntil,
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
                log.FromPlan,
                log.ToPlan,
                log.CreatedAt,
                log.StartsAt,
                log.ExpiresAt,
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
