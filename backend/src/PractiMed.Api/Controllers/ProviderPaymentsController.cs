using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Payments;
using PractiMed.Api.Plans;
using PractiMed.Api.Services;
using PractiMed.Api.Services.Images;

namespace PractiMed.Api.Controllers;

/// <summary>
/// The provider side of a manual wallet transfer: read what Gold costs and where to send the money,
/// then submit the transfer for review. A provider can never approve anything here, and nothing in
/// this controller writes the plan columns; only an admin approval does that.
/// </summary>
[ApiController]
[Route("api/provider")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderPaymentsController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly PaymentSettingsService _settings;

    public ProviderPaymentsController(PractiMedDbContext db, PaymentSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    [HttpGet("plan/payment")]
    public async Task<ActionResult<ProviderPaymentInfoDto>> Info(CancellationToken ct)
    {
        var info = await BuildInfoAsync(ct);
        return info is null
            ? NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.")
            : Ok(info);
    }

    private async Task<ProviderPaymentInfoDto?> BuildInfoAsync(CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => new { f.Id, f.Plan, f.PlanExpiresAt })
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            return null;
        }

        var settings = await _settings.ReadAsync(ct);
        var isGold = PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt);
        var latest = await LatestAsync(facility.Id, ct);

        return new ProviderPaymentInfoDto(
            settings.IsConfigured ? settings.Price : null,
            settings.Currency,
            settings.DurationDays,
            settings.IsConfigured ? settings.WalletNumber : null,
            settings.IsConfigured ? settings.WalletHolder : null,
            settings.IsConfigured,
            isGold,
            isGold ? facility.PlanExpiresAt : null,
            latest is not null && latest.Status == PaymentStatus.Pending,
            latest);
    }

    /// <summary>
    /// Records a claimed transfer. The amount is checked against the price the server holds, so a
    /// provider cannot submit a token amount and still be approved by mistake.
    /// </summary>
    [HttpPost("plan/payment")]
    [RequestSizeLimit(ImageRules.MaxBytesPerImage + 128 * 1024)]
    public async Task<ActionResult<ProviderPaymentInfoDto>> Submit(
        [FromForm] decimal? amount,
        [FromForm] string? reference,
        [FromForm] IFormFile? receipt,
        CancellationToken ct)
    {
        var facility = await _db.Facilities
            .Where(f => f.OwnerUserId == CurrentUserId)
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        var settings = await _settings.ReadAsync(ct);
        if (!settings.IsConfigured)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "التحويل اليدوي غير متاح حالياً. تواصل مع إدارة المنصة للتفعيل."));
        }

        if (PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt))
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "باقتك Gold مفعّلة بالفعل، ولا حاجة لدفعة جديدة الآن."));
        }

        var pending = await _db.PaymentRequests.AsNoTracking()
            .AnyAsync(p => p.FacilityId == facility.Id && p.Status == PaymentStatus.Pending, ct);
        if (pending)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "لديك طلب قيد المراجعة بالفعل. انتظر رد الإدارة قبل إرسال طلب آخر."));
        }

        if (amount is null || amount <= 0m)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "أدخل المبلغ الذي حوّلته."));
        }

        var submitted = Math.Round(amount.Value, 2);
        var expected = settings.Price!.Value;
        if (submitted != expected)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                $"المبلغ لا يطابق سعر الباقة: المطلوب {FormatMoney(expected)} {settings.Currency} والمُدخل {FormatMoney(submitted)} {settings.Currency}."));
        }

        var trimmedReference = (reference ?? string.Empty).Trim();
        if (trimmedReference.Length < 4 || trimmedReference.Length > 100)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "أدخل رقم العملية أو المرجع من محفظتك (٤ أحرف على الأقل)."));
        }

        int? receiptImageId = null;
        if (receipt is not null && receipt.Length > 0)
        {
            if (receipt.Length > ImageRules.MaxBytesPerImage)
            {
                return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                    $"حجم صورة الإيصال أكبر من الحد المسموح ({ImageRules.MaxBytesPerImage / (1024 * 1024)} ميجابايت)."));
            }

            byte[] bytes;
            await using (var stream = receipt.OpenReadStream())
            {
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer, ct);
                bytes = buffer.ToArray();
            }

            var header = bytes.AsSpan(0, Math.Min(bytes.Length, ImageRules.HeaderBytesToInspect));
            if (bytes.Length < 12 || !ImageRules.TryIdentify(header, out var contentType, out var extension))
            {
                return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                    "ملف الإيصال ليس صورة بصيغة مدعومة (JPG أو PNG أو WebP)."));
            }

            string? sizeReason = null;
            if (!ImageRules.TryReadDimensions(header, contentType, out var width, out var height)
                || !ImageRules.IsAcceptableSize(width, height, out sizeReason))
            {
                return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                    sizeReason ?? "تعذّر قراءة أبعاد صورة الإيصال. تأكد أن الملف صورة صحيحة."));
            }

            // Receipts live in the database on purpose: there is no public URL to guess, and only an
            // admin session can read the bytes back out.
            var image = new StoredImage
            {
                Key = $"receipt-{Guid.NewGuid():N}{extension}",
                ContentType = contentType,
                ByteSize = bytes.Length,
                Bytes = bytes,
                CreatedAt = DateTime.UtcNow
            };
            _db.StoredImages.Add(image);
            await _db.SaveChangesAsync(ct);
            receiptImageId = image.Id;
        }

        var request = new PaymentRequest
        {
            FacilityId = facility.Id,
            SubmittedByUserId = CurrentUserId,
            Kind = "FacilityPlan",
            Plan = PlanPolicy.Gold,
            Amount = submitted,
            Currency = settings.Currency,
            Reference = trimmedReference,
            Status = PaymentStatus.Pending,
            ReceiptImageId = receiptImageId,
            SubmittedAt = DateTime.UtcNow
        };

        _db.PaymentRequests.Add(request);
        await _db.SaveChangesAsync(ct);

        return Ok(await BuildInfoAsync(ct));
    }

    private async Task<ProviderPaymentRequestDto?> LatestAsync(int facilityId, CancellationToken ct) =>
        await _db.PaymentRequests.AsNoTracking()
            .Where(p => p.FacilityId == facilityId)
            .OrderByDescending(p => p.Id)
            .Select(p => new ProviderPaymentRequestDto(
                p.Id, p.Status, p.Amount, p.Currency, p.Reference, p.ReceiptImageId != null,
                p.SubmittedAt, p.ReviewedAt, p.RejectionReason, p.ActivatedUntil))
            .FirstOrDefaultAsync(ct);

    private static string FormatMoney(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
