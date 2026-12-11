using System.Net;

namespace PractiMed.Api.Services;

/// <summary>
/// The one message this site sends: the six-digit code that proves an email address. Arabic, right
/// to left, and short enough to read on a phone.
/// </summary>
public static class AccountMail
{
    public const string CodeSubject = "كود تأكيد حسابك في PractiMed";
    public const string ResetSubject = "كود تعيين كلمة مرور جديدة — PractiMed";
    public const string DeleteSubject = "كود تأكيد حذف الحساب — PractiMed";

    public static (string Html, string Text) VerificationCode(string fullName, string code, int lifetimeMinutes) =>
        Code(fullName, code, lifetimeMinutes, "تأكيد البريد الإلكتروني",
            "استخدم الكود التالي لتأكيد بريدك وفتح حسابك.");

    /// <summary>The same message shape, for a code that is about something else.</summary>
    public static (string Html, string Text) Code(
        string fullName, string code, int lifetimeMinutes, string title, string intro)
    {
        var name = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? "مرحباً" : fullName.Trim());

        var html = $@"<!DOCTYPE html>
<html lang=""ar"" dir=""rtl"">
<head><meta charset=""utf-8"" /><meta name=""viewport"" content=""width=device-width, initial-scale=1"" /></head>
<body style=""margin:0;padding:24px;background:#f4f6f8;font-family:Segoe UI,Tahoma,Arial,sans-serif;color:#1f2a37;"">
  <div style=""max-width:520px;margin:0 auto;background:#ffffff;border-radius:14px;padding:28px;"">
    <p style=""margin:0 0 8px;font-size:14px;color:#0f766e;font-weight:700;"">PractiMed</p>
    <h1 style=""margin:0 0 16px;font-size:20px;"">{title}</h1>
    <p style=""margin:0 0 16px;font-size:15px;line-height:1.7;"">{name}،</p>
    <p style=""margin:0 0 20px;font-size:15px;line-height:1.7;"">
      {intro} الكود صالح {lifetimeMinutes} دقيقة، ولمرة واحدة فقط.
    </p>
    <p dir=""ltr"" style=""margin:0 0 20px;text-align:center;font-size:34px;letter-spacing:10px;font-weight:700;color:#0f172a;background:#f1f5f9;border-radius:10px;padding:16px 8px;"">{code}</p>
    <p style=""margin:0 0 8px;font-size:14px;line-height:1.7;color:#475569;"">
      أدخل الكود في الصفحة المفتوحة أمامك. إن أغلقتها، اطلب كوداً جديداً من صفحة الدخول.
    </p>
    <p style=""margin:16px 0 0;font-size:13px;line-height:1.7;color:#64748b;"">
      إن لم تكن أنت من طلب هذا الكود، تجاهل هذه الرسالة ولن يتغيّر شيء في حسابك.
    </p>
  </div>
</body>
</html>";

        var text = $@"PractiMed — {title}

{(string.IsNullOrWhiteSpace(fullName) ? "مرحباً" : fullName.Trim())}،

{intro}

الكود: {code}

الكود صالح {lifetimeMinutes} دقيقة، ولمرة واحدة فقط.
إن لم تكن أنت من طلب هذا الكود، تجاهل هذه الرسالة ولن يتغيّر شيء في حسابك.";

        return (html, text);
    }
}
