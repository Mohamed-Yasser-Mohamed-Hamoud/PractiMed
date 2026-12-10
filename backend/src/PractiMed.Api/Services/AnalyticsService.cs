using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Services;

public interface IAnalyticsService
{
    /// <summary>Counts one event, or drops it. Returns true only when a new row was written.</summary>
    Task<bool> RecordAsync(int facilityId, FacilityMetricType metric, HttpContext http, CancellationToken ct = default);

    Task<ProviderAnalyticsDto> ReadAsync(int facilityId, bool isGold, string? range, CancellationToken ct = default);

    Task<IReadOnlyList<AdminMetricRowDto>> ReadForAdminAsync(int facilityId, CancellationToken ct = default);
}

/// <summary>
/// Lightweight, first-party counting: one row per facility, metric, day and visitor hash. No cookie,
/// no address and no user agent is stored, and a refresh is a no-op thanks to the unique index.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    /// <summary>Daily rows older than this are outside every read; lifetime totals live in their own table.</summary>
    public const int RetentionDays = 365;

    private static readonly (FacilityMetricType Type, string NameAr)[] MetricNames =
    {
        (FacilityMetricType.ProfileView, "مشاهدات الملف"),
        (FacilityMetricType.EquipmentView, "مشاهدات الأجهزة"),
        (FacilityMetricType.TrainingView, "مشاهدات التدريب"),
        (FacilityMetricType.PhoneClick, "نقرات الاتصال الهاتفي"),
        (FacilityMetricType.WhatsAppClick, "نقرات واتساب"),
        (FacilityMetricType.SearchAppearance, "الظهور في نتائج البحث")
    };

    private readonly PractiMedDbContext _db;
    private readonly IConfiguration _configuration;

    public AnalyticsService(PractiMedDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<bool> RecordAsync(int facilityId, FacilityMetricType metric, HttpContext http, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(metric))
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.Id == facilityId)
            .Select(f => new { f.Id, f.Plan, f.PlanExpiresAt, f.ApprovalStatus, f.IsActive, f.OwnerUserId })
            .FirstOrDefaultAsync(ct);

        // Only a live, approved, Gold facility is measured: a lapsed plan stops collecting as well as
        // stops displaying, and a pending or suspended facility has nothing public to measure.
        if (facility is null || !facility.IsActive || facility.ApprovalStatus != "Approved")
        {
            return false;
        }

        if (!PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt, now))
        {
            return false;
        }

        // The provider's own browsing is not a visit: it would inflate every number they look at.
        var userIdText = http.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdText, out var userId) && facility.OwnerUserId == userId)
        {
            return false;
        }

        var day = DateOnly.FromDateTime(now);
        var hash = VisitorHash(http, now);

        var exists = await _db.FacilityDailyMetrics.AsNoTracking().AnyAsync(
            m => m.FacilityId == facilityId && m.Metric == (byte)metric && m.EventDate == day && m.VisitorHash == hash,
            ct);
        if (exists)
        {
            return false;
        }

        _db.FacilityDailyMetrics.Add(new FacilityDailyMetric
        {
            FacilityId = facilityId,
            Metric = (byte)metric,
            EventDate = day,
            VisitorHash = hash
        });

        var total = await _db.FacilityMetricTotals
            .FirstOrDefaultAsync(t => t.FacilityId == facilityId && t.Metric == (byte)metric, ct);
        if (total is null)
        {
            _db.FacilityMetricTotals.Add(new FacilityMetricTotal
            {
                FacilityId = facilityId,
                Metric = (byte)metric,
                Total = 1
            });
        }
        else
        {
            total.Total += 1;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            // Two requests raced for the same (facility, metric, day, visitor) row; the unique index
            // kept one of them, which is exactly the intent.
            _db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<ProviderAnalyticsDto> ReadAsync(int facilityId, bool isGold, string? range, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var normalized = (range ?? "7").Trim().ToLowerInvariant();
        var from = normalized switch
        {
            "30" => today.AddDays(-29),
            "all" => today.AddDays(-(RetentionDays - 1)),
            _ => today.AddDays(-6)
        };
        if (normalized is not ("7" or "30" or "all"))
        {
            normalized = "7";
        }

        var rows = await _db.FacilityDailyMetrics.AsNoTracking()
            .Where(m => m.FacilityId == facilityId && m.EventDate >= from)
            .GroupBy(m => new { m.Metric, m.EventDate })
            .Select(g => new { g.Key.Metric, g.Key.EventDate, Count = g.Count() })
            .ToListAsync(ct);

        var totals = await _db.FacilityMetricTotals.AsNoTracking()
            .Where(t => t.FacilityId == facilityId)
            .ToListAsync(ct);

        var last7From = today.AddDays(-6);
        var last30From = today.AddDays(-29);

        var metrics = MetricNames.Select(m => new ProviderMetricDto(
            (byte)m.Type,
            m.NameAr,
            rows.Where(r => r.Metric == (byte)m.Type && r.EventDate >= last7From).Sum(r => (long)r.Count),
            rows.Where(r => r.Metric == (byte)m.Type && r.EventDate >= last30From).Sum(r => (long)r.Count),
            totals.FirstOrDefault(t => t.Metric == (byte)m.Type)?.Total ?? 0
        )).ToList();

        return new ProviderAnalyticsDto(normalized, isGold, from, today, metrics, 0, 0, 0);
    }

    public async Task<IReadOnlyList<AdminMetricRowDto>> ReadForAdminAsync(int facilityId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var last30From = today.AddDays(-29);

        var rows = await _db.FacilityDailyMetrics.AsNoTracking()
            .Where(m => m.FacilityId == facilityId && m.EventDate >= last30From)
            .GroupBy(m => m.Metric)
            .Select(g => new { Metric = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var totals = await _db.FacilityMetricTotals.AsNoTracking()
            .Where(t => t.FacilityId == facilityId)
            .ToListAsync(ct);

        return MetricNames
            .Select(m => new AdminMetricRowDto(
                (byte)m.Type,
                m.NameAr,
                totals.FirstOrDefault(t => t.Metric == (byte)m.Type)?.Total ?? 0,
                rows.FirstOrDefault(r => r.Metric == (byte)m.Type)?.Count ?? 0))
            .ToList();
    }

    /// <summary>16 hex characters of SHA-256 over the client, the user agent and a salt that changes daily.</summary>
    private string VisitorHash(HttpContext http, DateTime now)
    {
        var salt = _configuration["Analytics:Salt"] ?? "practimed-analytics";
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var agent = http.Request.Headers.UserAgent.ToString();
        var day = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}|{day}|{ip}|{agent}"));
        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }
}
