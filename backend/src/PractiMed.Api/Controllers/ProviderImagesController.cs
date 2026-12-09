using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Services.Images;

namespace PractiMed.Api.Controllers;

/// <summary>Upload and removal of facility, equipment and training images for the signed-in provider.</summary>
[ApiController]
[Route("api/provider")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderImagesController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IProviderImageStore _store;
    private readonly ImageStoreStatus _status;

    public ProviderImagesController(PractiMedDbContext db, IProviderImageStore store, ImageStoreStatus status)
    {
        _db = db;
        _store = store;
        _status = status;
    }

    /// <summary>What the host found at startup, so a storage problem is visible from the portal.</summary>
    [HttpGet("images/status")]
    public IActionResult Status()
    {
        var (kind, health) = _status.Snapshot();
        return Ok(new
        {
            store = kind,
            probed = health is not null,
            writable = health?.IsWritable ?? false,
            detail = health?.Detail,
            maxBytesPerImage = ImageRules.MaxBytesPerImage
        });
    }

    [HttpPost("facility/images")]
    [RequireAntiforgery]
    [RequestSizeLimit(ImageRules.MaxBytesPerImage + 64 * 1024)]
    public async Task<IActionResult> UploadFacilityImage([FromForm] IFormFile? file, [FromForm] string? altText, [FromForm] bool isCover, CancellationToken ct)
    {
        var facilityId = await _db.Facilities.Where(f => f.OwnerUserId == CurrentUserId).Select(f => (int?)f.Id).FirstOrDefaultAsync(ct);
        if (facilityId is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        var count = await _db.FacilityImages.CountAsync(i => i.FacilityId == facilityId.Value, ct);
        return await StoreAndAttachAsync(file, altText, ImageRules.MaxFacilityImages, count, ct, async (url, alt) =>
        {
            var image = new FacilityImage
            {
                FacilityId = facilityId.Value,
                ImageUrl = url,
                AltText = alt,
                IsCover = isCover && count == 0,
                SortOrder = count
            };
            _db.FacilityImages.Add(image);
            await _db.SaveChangesAsync(ct);
            return (image.Id, image.ImageUrl);
        });
    }

    [HttpDelete("facility/images/{imageId:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> DeleteFacilityImage(int imageId, CancellationToken ct)
    {
        var image = await _db.FacilityImages
            .FirstOrDefaultAsync(i => i.Id == imageId && i.Facility.OwnerUserId == CurrentUserId, ct);
        if (image is null)
        {
            return NotFoundArabic("هذه الصورة غير موجودة أو لا تخص منشأتك.");
        }

        _db.FacilityImages.Remove(image);
        await _db.SaveChangesAsync(ct);
        await DeleteStoredAsync(image.ImageUrl, ct);
        return NoContent();
    }

    [HttpPost("equipment/{equipmentId:int}/images")]
    [RequireAntiforgery]
    [RequestSizeLimit(ImageRules.MaxBytesPerImage + 64 * 1024)]
    public async Task<IActionResult> UploadEquipmentImage(int equipmentId, [FromForm] IFormFile? file, [FromForm] string? altText, CancellationToken ct)
    {
        var owned = await _db.Equipment.AnyAsync(e => e.Id == equipmentId && e.Facility.OwnerUserId == CurrentUserId, ct);
        if (!owned)
        {
            return NotFoundArabic("هذا الجهاز غير موجود أو لا يخص منشأتك.");
        }

        var count = await _db.EquipmentImages.CountAsync(i => i.EquipmentId == equipmentId, ct);
        return await StoreAndAttachAsync(file, altText, ImageRules.MaxEquipmentImages, count, ct, async (url, alt) =>
        {
            var image = new EquipmentImage
            {
                EquipmentId = equipmentId,
                ImageUrl = url,
                AltText = alt,
                SortOrder = count
            };
            _db.EquipmentImages.Add(image);
            await _db.SaveChangesAsync(ct);
            return (image.Id, image.ImageUrl);
        });
    }

    [HttpDelete("equipment/images/{imageId:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> DeleteEquipmentImage(int imageId, CancellationToken ct)
    {
        var image = await _db.EquipmentImages
            .FirstOrDefaultAsync(i => i.Id == imageId && i.Equipment.Facility.OwnerUserId == CurrentUserId, ct);
        if (image is null)
        {
            return NotFoundArabic("هذه الصورة غير موجودة أو لا تخص منشأتك.");
        }

        _db.EquipmentImages.Remove(image);
        await _db.SaveChangesAsync(ct);
        await DeleteStoredAsync(image.ImageUrl, ct);
        return NoContent();
    }

    [HttpPost("training/{trainingId:int}/images")]
    [RequireAntiforgery]
    [RequestSizeLimit(ImageRules.MaxBytesPerImage + 64 * 1024)]
    public async Task<IActionResult> UploadTrainingImage(int trainingId, [FromForm] IFormFile? file, [FromForm] string? altText, CancellationToken ct)
    {
        var owned = await _db.TrainingOpportunities.AnyAsync(t => t.Id == trainingId && t.Facility.OwnerUserId == CurrentUserId, ct);
        if (!owned)
        {
            return NotFoundArabic("هذه الفرصة التدريبية غير موجودة أو لا تخص منشأتك.");
        }

        var count = await _db.TrainingImages.CountAsync(i => i.TrainingOpportunityId == trainingId, ct);
        return await StoreAndAttachAsync(file, altText, ImageRules.MaxTrainingImages, count, ct, async (url, alt) =>
        {
            var image = new TrainingImage
            {
                TrainingOpportunityId = trainingId,
                ImageUrl = url,
                AltText = alt,
                SortOrder = count
            };
            _db.TrainingImages.Add(image);
            await _db.SaveChangesAsync(ct);
            return (image.Id, image.ImageUrl);
        });
    }

    [HttpDelete("training/images/{imageId:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> DeleteTrainingImage(int imageId, CancellationToken ct)
    {
        var image = await _db.TrainingImages
            .FirstOrDefaultAsync(i => i.Id == imageId && i.TrainingOpportunity.Facility.OwnerUserId == CurrentUserId, ct);
        if (image is null)
        {
            return NotFoundArabic("هذه الصورة غير موجودة أو لا تخص منشأتك.");
        }

        _db.TrainingImages.Remove(image);
        await _db.SaveChangesAsync(ct);
        await DeleteStoredAsync(image.ImageUrl, ct);
        return NoContent();
    }

    private async Task<IActionResult> StoreAndAttachAsync(
        IFormFile? file,
        string? altText,
        int cap,
        int existingCount,
        CancellationToken ct,
        Func<string, string?, Task<(int Id, string Url)>> attach)
    {
        var (_, health) = _status.Snapshot();
        if (health is not null && !health.IsWritable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiErrorResponse(
                StatusCodes.Status503ServiceUnavailable,
                "Storage Unavailable",
                "تعذّر حفظ الصورة لأن مجلد التخزين على الخادم غير قابل للكتابة. أبلغ الدعم الفني."));
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request", "لم يتم اختيار صورة."));
        }

        if (file.Length > ImageRules.MaxBytesPerImage)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                $"حجم الصورة أكبر من الحد المسموح ({ImageRules.MaxBytesPerImage / (1024 * 1024)} ميجابايت)."));
        }

        if (existingCount >= cap)
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                $"لا يمكن إضافة أكثر من {cap} صور."));
        }

        await using var stream = file.OpenReadStream();
        var header = new byte[ImageRules.HeaderBytesToInspect];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        if (read < 12 || !ImageRules.TryIdentify(header.AsSpan(0, read), out var contentType, out _))
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                "الملف ليس صورة بصيغة مدعومة (JPG أو PNG أو WebP)."));
        }

        string? sizeReason = null;
        if (!ImageRules.TryReadDimensions(header.AsSpan(0, read), contentType, out var width, out var height)
            || !ImageRules.IsAcceptableSize(width, height, out sizeReason))
        {
            return BadRequest(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Bad Request",
                sizeReason ?? "تعذّر قراءة أبعاد الصورة. تأكد أن الملف صورة صحيحة."));
        }

        stream.Position = 0;
        var key = await _store.SaveAsync(stream, contentType, ct);
        var url = $"/api/images/{key}";
        var attached = await attach(url, altText?.Trim());

        return StatusCode(StatusCodes.Status201Created, new { id = attached.Id, imageUrl = attached.Url });
    }

    private async Task DeleteStoredAsync(string imageUrl, CancellationToken ct)
    {
        const string prefix = "/api/images/";
        if (imageUrl.StartsWith(prefix, StringComparison.Ordinal))
        {
            await _store.DeleteAsync(imageUrl[prefix.Length..], ct);
        }
    }
}

/// <summary>
/// Serves a stored image by key. An image is public only while its owning facility is approved and
/// active; an owner previewing their own upload stays behind the cookie identity and is never cached
/// by a shared proxy. Anything else answers 404, so a pending facility's ids do not leak.
/// </summary>
[ApiController]
[Route("api/images")]
[EnableRateLimiting("public-api")]
public class ImagesController : ControllerBase
{
    private readonly IProviderImageStore _store;
    private readonly PractiMedDbContext _db;

    public ImagesController(IProviderImageStore store, PractiMedDbContext db)
    {
        _store = store;
        _db = db;
    }

    [HttpGet("{key}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(string key, CancellationToken ct)
    {
        if (!FileSystemImageStore.IsWellFormed(key))
        {
            return NotFound();
        }

        var url = $"/api/images/{key}";
        var owner = await OwnerOfAsync(url, ct);
        if (owner is null)
        {
            return NotFound();
        }

        var isPublic = owner.Approved && owner.Active;
        var isOwnerPreview = !isPublic
            && User.Identity?.IsAuthenticated == true
            && owner.OwnerUserId is not null
            && owner.OwnerUserId == CurrentUserIdOrNull();

        if (!isPublic && !isOwnerPreview)
        {
            return NotFound();
        }

        var stored = await _store.OpenAsync(key, ct);
        if (stored is null)
        {
            return NotFound();
        }

        if (isPublic)
        {
            Response.Headers.CacheControl = "public, max-age=86400";
        }
        else
        {
            // The owner's own pending upload: private and never cached anywhere.
            Response.Headers.CacheControl = "no-store, private";
            Response.Headers.Pragma = "no-cache";
        }

        return File(stored.Content, stored.ContentType);
    }

    private int? CurrentUserIdOrNull()
    {
        var raw = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(raw, out var id) ? id : null;
    }

    private async Task<ImageOwner?> OwnerOfAsync(string url, CancellationToken ct)
    {
        var facility = await _db.FacilityImages
            .Where(i => i.ImageUrl == url)
            .Select(i => new ImageOwner(i.Facility.ApprovalStatus, i.Facility.IsActive, i.Facility.OwnerUserId))
            .FirstOrDefaultAsync(ct);
        if (facility is not null)
        {
            return facility;
        }

        var equipment = await _db.EquipmentImages
            .Where(i => i.ImageUrl == url)
            .Select(i => new ImageOwner(i.Equipment.Facility.ApprovalStatus, i.Equipment.Facility.IsActive, i.Equipment.Facility.OwnerUserId))
            .FirstOrDefaultAsync(ct);
        if (equipment is not null)
        {
            return equipment;
        }

        return await _db.TrainingImages
            .Where(i => i.ImageUrl == url)
            .Select(i => new ImageOwner(i.TrainingOpportunity.Facility.ApprovalStatus, i.TrainingOpportunity.Facility.IsActive, i.TrainingOpportunity.Facility.OwnerUserId))
            .FirstOrDefaultAsync(ct);
    }

    private sealed record ImageOwner(string ApprovalStatus, bool IsActive, int? OwnerUserId)
    {
        public bool Approved => string.Equals(ApprovalStatus, "Approved", StringComparison.Ordinal);
        public bool Active => IsActive;
    }
}
