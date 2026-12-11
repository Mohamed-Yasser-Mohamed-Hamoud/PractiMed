using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services;

/// <summary>
/// Per-account protection against password guessing. Five wrong passwords inside fifteen minutes
/// lock that account for five minutes; a correct sign-in wipes the counter. The per-IP limiter still
/// runs underneath, this only decides when one account has been guessed at too often.
/// </summary>
public static class AccountSecurity
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan Lockout = TimeSpan.FromMinutes(5);

    /// <summary>The moment the lock lifts, or null when the account is not locked.</summary>
    public static async Task<DateTime?> LockedUntilAsync(PractiMedDbContext db, int userId, CancellationToken ct)
    {
        var row = await db.LoginThrottles.AsNoTracking().FirstOrDefaultAsync(t => t.UserId == userId, ct);
        return row?.LockedUntil is { } until && until > DateTime.UtcNow ? until : null;
    }

    /// <summary>Counts one wrong password and reports the lock it just caused, if any.</summary>
    public static async Task<DateTime?> RecordFailureAsync(PractiMedDbContext db, int userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var row = await db.LoginThrottles.FirstOrDefaultAsync(t => t.UserId == userId, ct);
        if (row is null)
        {
            row = new LoginThrottle { UserId = userId, WindowStartedAt = now };
            db.LoginThrottles.Add(row);
        }

        // A window older than the failure window starts again, so yesterday's mistakes do not count.
        if (now - row.WindowStartedAt > FailureWindow)
        {
            row.WindowStartedAt = now;
            row.FailedCount = 0;
        }

        row.FailedCount++;
        row.LastFailedAt = now;

        DateTime? lockedUntil = null;
        if (row.FailedCount >= MaxFailedLogins)
        {
            row.LockedUntil = now.Add(Lockout);
            row.FailedCount = 0;
            row.WindowStartedAt = now;
            lockedUntil = row.LockedUntil;
        }

        await db.SaveChangesAsync(ct);
        return lockedUntil;
    }

    /// <summary>A good sign-in clears the counter and any lock.</summary>
    public static async Task ClearFailuresAsync(PractiMedDbContext db, int userId, CancellationToken ct)
    {
        var row = await db.LoginThrottles.FirstOrDefaultAsync(t => t.UserId == userId, ct);
        if (row is null)
        {
            return;
        }

        row.FailedCount = 0;
        row.LockedUntil = null;
        row.WindowStartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The Arabic sentence the sign-in page shows while an account is locked.</summary>
    public static string LockedMessage(DateTime until)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((until - DateTime.UtcNow).TotalMinutes));
        var wait = minutes switch
        {
            1 => "دقيقة واحدة",
            2 => "دقيقتين",
            <= 10 => $"{minutes} دقائق",
            _ => $"{minutes} دقيقة"
        };

        return $"تم إيقاف المحاولات على هذا الحساب بعد أخطاء متكررة في كلمة المرور. جرّب بعد {wait}، أو استخدم «نسيت كلمة المرور» لتعيين كلمة جديدة.";
    }
}
