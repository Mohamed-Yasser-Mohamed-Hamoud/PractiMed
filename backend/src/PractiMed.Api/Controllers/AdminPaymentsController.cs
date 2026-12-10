using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Filters;
using PractiMed.Api.Payments;
using PractiMed.Api.Plans;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// The admin side of manual wallet transfers: the pending queue, the private receipt, the one-click
/// approval that reuses the manual activation, the rejection with a reason the provider reads, and
/// the two settings the provider page needs (price and wallet number).
/// </summary>
[ApiController]
[Route("api/admin")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "AdminOnly")]
public class AdminPaymentsController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly PaymentSettingsService _settings;

    public AdminPaymentsController(PractiMedDbContext db, PaymentSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    private int? CurrentAdminId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private string? CurrentAdminEmail => User.FindFirstValue(ClaimTypes.Email);

    [HttpGet("payments")]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<AdminPaymentsDto>> Queue(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 200 ? 50 : pageSize;

        var query = _db.PaymentRequests.AsNoTracking();
        if (PaymentStatus.IsKnown(status))
        {
            query = query.Where(p => p.Status == status);
        }

        var rows = await query
            .OrderBy(p => p.Status == PaymentStatus.Pending ? 0 : 1)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new AdminPaymentRowDto(
                p.Id,
                p.FacilityId,
                p.Facility != null ? p.Facility.NameAr : string.Empty,
                p.Facility != null && p.Facility.OwnerUser != null ? p.Facility.OwnerUser.Email : null,
                p.Plan,
                p.Amount,
                p.Currency,
                p.Reference,
                p.ReceiptImageId != null,
                p.Status,
                p.SubmittedAt,
                p.ReviewedAt,
                p.ReviewedByEmail,
                p.RejectionReason,
                p.ActivatedUntil,
                p.Facility != null && p.Facility.IsDemoData))
            .ToListAsync(ct);

        return Ok(new AdminPaymentsDto(
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Pending, ct),
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Approved, ct),
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Rejected, ct),
            rows));
    }

    /// <summary>
    /// The receipt bytes. There is no public URL for a receipt: this is the only way to read one, and
    /// it needs an admin session with the subscriptions permission.
    /// </summary>
    [HttpGet("payments/{id:int}/receipt")]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<IActionResult> Receipt(int id, CancellationToken ct)
    {
        var row = await _db.PaymentRequests.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new { p.ReceiptImageId })
            .FirstOrDefaultAsync(ct);

        if (row?.ReceiptImageId is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "لا يوجد إيصال مرفق بهذا الطلب."));
        }

        var image = await _db.StoredImages.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == row.ReceiptImageId.Value, ct);

        if (image is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "لا يوجد إيصال مرفق بهذا الطلب."));
        }

        Response.Headers.CacheControl = "no-store, private";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Bytes, image.ContentType);
    }

    /// <summary>
    /// Approves a transfer: the same activation the manual plan change performs, called through
    /// PlanActivation, then the request is closed and both the plan history and the audit log record it.
    /// </summary>
    [HttpPost("payments/{id:int}/approve")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<AdminPaymentsDto>> Approve(int id, PaymentApproveRequest? request, CancellationToken ct)
    {
        var payment = await _db.PaymentRequests
            .Include(p => p.Facility)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (payment is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "الطلب غير موجود."));
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Conflict(new ApiErrorResponse(StatusCodes.Status409Conflict, "Conflict",
                "تمت مراجعة هذا الطلب من قبل."));
        }

        var settings = await _settings.ReadAsync(ct);
        var days = request?.Days is > 0 and <= 3650 ? request!.Days!.Value : settings.DurationDays;
        var now = DateTime.UtcNow;

        var facility = payment.Facility;
        if (facility is null)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "هذا الطلب غير مرتبط بمنشأة."));
        }
        // A renewal stacks on whatever is left, so nobody loses paid days by paying early.
        var currentExpiry = PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt, now) ? facility.PlanExpiresAt : null;
        var startsAt = facility.PlanStartedAt ?? now;
        var expiresAt = (currentExpiry ?? now).AddDays(days);

        var note = $"دفعة تحويل يدوي #{payment.Id} — مرجع {payment.Reference}";
        PlanActivation.Apply(_db, facility, PlanPolicy.Gold, startsAt, expiresAt, note, CurrentAdminId, CurrentAdminEmail, now);

        payment.Status = PaymentStatus.Approved;
        payment.ReviewedAt = now;
        payment.ReviewedByUserId = CurrentAdminId;
        payment.ReviewedByEmail = CurrentAdminEmail;
        payment.ActivatedUntil = expiresAt;

        AdminAudit.Record(_db, HttpContext, AdminAudit.PaymentApproved, "payment", payment.Id,
            $"facility {facility.Id}; {payment.Amount.ToString("0.##", CultureInfo.InvariantCulture)} {payment.Currency}; ref {payment.Reference}; Gold until {expiresAt:u}. {request?.Note}".Trim());

        await _db.SaveChangesAsync(ct);
        return Ok(await QueueRowsAsync(ct));
    }

    [HttpPost("payments/{id:int}/reject")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<AdminPaymentsDto>> Reject(int id, PaymentRejectRequest request, CancellationToken ct)
    {
        var reason = (request?.Reason ?? string.Empty).Trim();
        if (reason.Length < 3)
        {
            ModelState.AddModelError(nameof(request.Reason), "اكتب سبب الرفض ليصل إلى المنشأة.");
            return ValidationProblem(ModelState);
        }

        var payment = await _db.PaymentRequests.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payment is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "الطلب غير موجود."));
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Conflict(new ApiErrorResponse(StatusCodes.Status409Conflict, "Conflict",
                "تمت مراجعة هذا الطلب من قبل."));
        }

        var now = DateTime.UtcNow;
        payment.Status = PaymentStatus.Rejected;
        payment.ReviewedAt = now;
        payment.ReviewedByUserId = CurrentAdminId;
        payment.ReviewedByEmail = CurrentAdminEmail;
        payment.RejectionReason = reason.Length > 500 ? reason[..500] : reason;

        AdminAudit.Record(_db, HttpContext, AdminAudit.PaymentRejected, "payment", payment.Id,
            $"facility {payment.FacilityId}; ref {payment.Reference}; reason: {payment.RejectionReason}");

        await _db.SaveChangesAsync(ct);
        return Ok(await QueueRowsAsync(ct));
    }

    [HttpGet("payment-settings")]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<PaymentSettingsDto>> GetSettings(CancellationToken ct)
    {
        var settings = await _settings.ReadAsync(ct);
        return Ok(new PaymentSettingsDto(
            settings.Price, settings.Currency, settings.WalletNumber, settings.WalletHolder, settings.DurationDays, settings.UpdatedAt));
    }

    [HttpPut("payment-settings")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<PaymentSettingsDto>> PutSettings(PaymentSettingsUpdateRequest request, CancellationToken ct)
    {
        if (request.Price is < 0m or > 1_000_000m)
        {
            ModelState.AddModelError(nameof(request.Price), "أدخل سعراً صحيحاً بالجنيه (أو اتركه فارغاً لعدم التفعيل).");
        }

        if (request.DurationDays is < 1 or > 3650)
        {
            ModelState.AddModelError(nameof(request.DurationDays), "مدة الباقة يجب أن تكون بين يوم و٣٦٥٠ يوماً.");
        }

        if ((request.WalletNumber ?? string.Empty).Trim().Length > 40)
        {
            ModelState.AddModelError(nameof(request.WalletNumber), "رقم المحفظة أطول من المسموح.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var settings = await _settings.WriteAsync(request.Price, request.WalletNumber, request.WalletHolder, request.DurationDays, CurrentAdminEmail, ct);

        AdminAudit.Record(_db, HttpContext, AdminAudit.PaymentSettingsChanged, "settings", null,
            $"price {(settings.Price?.ToString("0.##", CultureInfo.InvariantCulture) ?? "unset")} {settings.Currency}; wallet {(string.IsNullOrEmpty(settings.WalletNumber) ? "unset" : "set")}; days {settings.DurationDays}");
        await _db.SaveChangesAsync(ct);

        return Ok(new PaymentSettingsDto(
            settings.Price, settings.Currency, settings.WalletNumber, settings.WalletHolder, settings.DurationDays, settings.UpdatedAt));
    }

    private async Task<AdminPaymentsDto> QueueRowsAsync(CancellationToken ct)
    {
        var rows = await _db.PaymentRequests.AsNoTracking()
            .OrderBy(p => p.Status == PaymentStatus.Pending ? 0 : 1)
            .ThenByDescending(p => p.Id)
            .Take(50)
            .Select(p => new AdminPaymentRowDto(
                p.Id,
                p.FacilityId,
                p.Facility != null ? p.Facility.NameAr : string.Empty,
                p.Facility != null && p.Facility.OwnerUser != null ? p.Facility.OwnerUser.Email : null,
                p.Plan,
                p.Amount,
                p.Currency,
                p.Reference,
                p.ReceiptImageId != null,
                p.Status,
                p.SubmittedAt,
                p.ReviewedAt,
                p.ReviewedByEmail,
                p.RejectionReason,
                p.ActivatedUntil,
                p.Facility != null && p.Facility.IsDemoData))
            .ToListAsync(ct);

        return new AdminPaymentsDto(
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Pending, ct),
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Approved, ct),
            await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Rejected, ct),
            rows);
    }
}
