using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services;

/// <summary>
/// Issues and checks the codes that are not about opening an account: a new password, or proving the
/// mailbox before the account is deleted. Same rules as the sign-up code: six digits, fifteen minutes,
/// one use, ten tries, and no second code within a minute.
/// </summary>
public static class AccountCodes
{
    /// <summary>Sent, or the sentence to show when it was not.</summary>
    public static async Task<(bool Sent, string? Error)> IssueAsync(
        PractiMedDbContext db, IEmailSender mail, User user, string purpose, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var row = await db.EmailCodeRequests.FirstOrDefaultAsync(r => r.UserId == user.Id && r.Purpose == purpose, ct);

        if (row?.SentAt is not null &&
            row.SentAt.Value.AddSeconds(VerificationCodes.ResendCooldownSeconds) > now)
        {
            return (false, "انتظر دقيقة قبل طلب كود جديد.");
        }

        var code = VerificationCodes.Create();
        if (row is null)
        {
            row = new EmailCodeRequest { UserId = user.Id, Purpose = purpose };
            db.EmailCodeRequests.Add(row);
        }

        row.CodeHash = VerificationCodes.HashFor(user.Id, purpose, code);
        row.CreatedAt = now;
        row.ExpiresAt = now.AddMinutes(VerificationCodes.LifetimeMinutes);
        row.SentAt = now;
        row.Attempts = 0;
        row.UsedAt = null;
        await db.SaveChangesAsync(ct);

        var (title, intro, subject) = purpose switch
        {
            EmailCodeRequest.AccountDelete => (
                "تأكيد حذف الحساب",
                "وصلنا طلب لحذف حسابك. الكود التالي يؤكد أنك صاحب الحساب، وبعده يُحذف الحساب نهائياً.",
                AccountMail.DeleteSubject),
            _ => (
                "تعيين كلمة مرور جديدة",
                "وصلنا طلب لتعيين كلمة مرور جديدة لحسابك.",
                AccountMail.ResetSubject)
        };

        var (html, text) = AccountMail.Code(user.FullName, code, VerificationCodes.LifetimeMinutes, title, intro);
        var sent = await mail.SendAsync(user.Email, subject, html, text, ct);
        return (sent, sent ? null : "تعذّر إرسال البريد الآن. حاول بعد قليل.");
    }

    /// <summary>Null when the code is right and is now used up; otherwise the sentence to show.</summary>
    public static async Task<string?> VerifyAsync(
        PractiMedDbContext db, int userId, string purpose, string typedCode, CancellationToken ct)
    {
        var row = await db.EmailCodeRequests.FirstOrDefaultAsync(r => r.UserId == userId && r.Purpose == purpose, ct);
        if (row is null || row.UsedAt is not null)
        {
            return "الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً.";
        }

        if (row.Attempts >= VerificationCodes.MaxAttempts)
        {
            return "محاولات كثيرة على هذا الكود. اطلب كوداً جديداً.";
        }

        row.Attempts++;
        row.LastAttemptAt = DateTime.UtcNow;

        var code = VerificationCodes.Normalize(typedCode);
        var accepted = row.ExpiresAt >= DateTime.UtcNow &&
                       VerificationCodes.MatchesFor(userId, purpose, row.CodeHash, code);

        if (!accepted)
        {
            await db.SaveChangesAsync(ct);
            return "الكود غير صحيح أو انتهت صلاحيته. اطلب كوداً جديداً.";
        }

        row.UsedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>
    /// Whether this account signs in with a password it chose, or only through Google. The confirmation
    /// row records which door the account came through, and that is the only durable trace of it.
    /// </summary>
    public static async Task<bool> HasPasswordAsync(PractiMedDbContext db, int userId, CancellationToken ct)
    {
        var note = await db.AccountConfirmations.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => c.Note)
            .FirstOrDefaultAsync(ct);
        return !string.Equals(note, "google", StringComparison.OrdinalIgnoreCase);
    }
}
