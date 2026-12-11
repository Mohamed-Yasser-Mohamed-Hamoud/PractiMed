using System.Security.Claims;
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

/// <summary>Shared plumbing for the provider portal: who is signed in.</summary>
public abstract class ProviderControllerBase : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected NotFoundObjectResult NotFoundArabic(string message) =>
        new(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", message));

    /// <summary>Removes the stored file behind an image URL; safe to call for URLs that are not ours.</summary>
    protected static async Task DeleteStoredImageAsync(IProviderImageStore store, string imageUrl, CancellationToken ct)
    {
        const string prefix = "/api/images/";
        if (imageUrl.StartsWith(prefix, StringComparison.Ordinal))
        {
            await store.DeleteAsync(imageUrl[prefix.Length..], ct);
        }
    }
}

[ApiController]
[Route("api/provider/facility")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderFacilityController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;

    public ProviderFacilityController(PractiMedDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<ProviderFacilityDetailDto>> Get(CancellationToken ct)
    {
        var facility = await OwnFacilityQuery().AsNoTracking().FirstOrDefaultAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        return Ok(ToDetail(facility));
    }

    [HttpPut]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderFacilityDetailDto>> Update(ProviderFacilityUpdateRequest request, CancellationToken ct)
    {
        var facility = await OwnFacilityQuery().FirstOrDefaultAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!await _db.Governorates.AnyAsync(g => g.Id == request.GovernorateId, ct))
        {
            ModelState.AddModelError(nameof(request.GovernorateId), "المحافظة غير صحيحة.");
        }

        var specialtyIds = request.SpecialtyIds.Distinct().ToArray();
        var known = await _db.Specialties.Where(s => specialtyIds.Contains(s.Id)).Select(s => s.Id).ToListAsync(ct);
        if (specialtyIds.Except(known).Any())
        {
            ModelState.AddModelError(nameof(request.SpecialtyIds), "أحد التخصصات المختارة غير صحيح.");
        }

        var goldActive = Plans.PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt);
        var requestedHighlights = string.IsNullOrWhiteSpace(request.HighlightsAr) ? null : request.HighlightsAr.Trim();
        if (!goldActive && requestedHighlights is not null && requestedHighlights != facility.HighlightsAr)
        {
            ModelState.AddModelError(nameof(request.HighlightsAr),
                "القسم الإضافي في الملف التعريفي متاح في باقة Gold فقط.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (goldActive)
        {
            facility.HighlightsAr = requestedHighlights;
        }

        facility.NameAr = request.NameAr.Trim();
        facility.DescriptionAr = request.DescriptionAr.Trim();
        facility.GovernorateId = request.GovernorateId;
        facility.CityArea = request.CityArea.Trim();
        facility.Address = request.Address.Trim();
        facility.WorkingHours = request.WorkingHours?.Trim();
        facility.SupervisionPolicyAr = request.SupervisionPolicyAr?.Trim();

        facility.Contact ??= new FacilityContact { FacilityId = facility.Id };
        facility.Contact.PhoneNumber = request.PhoneNumber?.Trim();
        facility.Contact.WhatsAppNumber = request.WhatsAppNumber?.Trim();
        facility.Contact.Email = request.Email?.Trim();
        facility.Contact.Website = request.Website?.Trim();

        // The declared set is replaced, never merged, so a specialty can be removed again.
        // Diff rather than clear-and-readd: the join rows carry a composite key, and re-adding a
        // kept pair in the same unit of work would collide with the row still tracked for delete.
        var keptIds = facility.Specialties.Select(s => s.SpecialtyId).ToArray();
        foreach (var removed in facility.Specialties.Where(s => !specialtyIds.Contains(s.SpecialtyId)).ToList())
        {
            facility.Specialties.Remove(removed);
            _db.FacilitySpecialties.Remove(removed);
        }

        foreach (var addedId in specialtyIds.Where(id => !keptIds.Contains(id)))
        {
            facility.Specialties.Add(new FacilitySpecialty { FacilityId = facility.Id, SpecialtyId = addedId });
        }

        await _db.SaveChangesAsync(ct);

        var saved = await OwnFacilityQuery().AsNoTracking().FirstAsync(f => f.Id == facility.Id, ct);
        return Ok(ToDetail(saved));
    }

    private IQueryable<Facility> OwnFacilityQuery() => _db.Facilities
        .Include(f => f.FacilityType)
        .Include(f => f.Governorate)
        .Include(f => f.Contact)
        .Include(f => f.Images)
        .Include(f => f.Specialties).ThenInclude(s => s.Specialty)
        .Include(f => f.Equipment)
        .Include(f => f.TrainingOpportunities)
        .Where(f => f.OwnerUserId == CurrentUserId);

    private static ProviderFacilityDetailDto ToDetail(Facility f) => new(
        f.Id,
        f.NameAr,
        f.DescriptionAr,
        f.FacilityTypeId,
        f.FacilityType.NameAr,
        f.GovernorateId,
        f.Governorate.NameAr,
        f.CityArea,
        f.Address,
        f.WorkingHours,
        f.SupervisionPolicyAr,
        f.ApprovalStatus,
        f.IsActive,
        f.Contact is null ? null : new ProviderContactDto(
            f.Contact.PhoneNumber, f.Contact.WhatsAppNumber, f.Contact.Email, f.Contact.Website),
        f.Specialties
            .Select(s => new ProviderSpecialtyDto(s.SpecialtyId, s.Specialty.NameAr))
            .OrderBy(s => s.Id)
            .ToList(),
        f.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new ProviderImageDto(i.Id, i.ImageUrl, i.AltText, i.IsCover, i.SortOrder))
            .ToList(),
        f.Equipment.Count,
        f.TrainingOpportunities.Count,
        Plans.PlanPolicy.IsGoldActive(f.Plan, f.PlanExpiresAt),
        f.HighlightsAr,
        f.IsDemoData);
}

[ApiController]
[Route("api/provider/equipment")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderEquipmentController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IProviderImageStore _images;

    public ProviderEquipmentController(PractiMedDbContext db, IProviderImageStore images)
    {
        _db = db;
        _images = images;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var items = await _db.Equipment
            .AsNoTracking()
            .Where(e => e.Facility.OwnerUserId == CurrentUserId)
            .OrderByDescending(e => e.Id)
            .Select(e => new
            {
                e.Id,
                e.NameAr,
                e.DescriptionAr,
                e.CategoryId,
                CategoryNameAr = e.Category.NameAr,
                e.SpecialtyId,
                SpecialtyNameAr = e.Specialty.NameAr,
                e.IsAvailable,
                e.IsSupervised,
                ImageCount = e.Images.Count
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var item = await _db.Equipment
            .AsNoTracking()
            .Where(e => e.Id == id && e.Facility.OwnerUserId == CurrentUserId)
            .Select(e => new
            {
                e.Id,
                e.NameAr,
                e.NameEn,
                e.DescriptionAr,
                e.CategoryId,
                e.SpecialtyId,
                e.IsAvailable,
                e.IsSupervised,
                e.SupervisionInfoAr,
                e.UsageRequirementsAr,
                e.CapabilitiesText,
                e.ApplicationsText,
                Images = e.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new { i.Id, i.ImageUrl, i.AltText, i.SortOrder })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        return item is null ? NotFoundArabic("هذا الجهاز غير موجود أو لا يخص منشأتك.") : Ok(item);
    }

    [HttpPost]
    [RequireAntiforgery]
    public async Task<IActionResult> Create(EquipmentUpsertRequest request, CancellationToken ct)
    {
        var facilityId = await OwnFacilityIdAsync(ct);
        if (facilityId is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        await ValidateLookupsAsync(request.CategoryId, request.SpecialtyId, ct);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var equipment = new Equipment
        {
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn?.Trim(),
            DescriptionAr = request.DescriptionAr.Trim(),
            FacilityId = facilityId.Value,
            CategoryId = request.CategoryId,
            SpecialtyId = request.SpecialtyId,
            IsAvailable = request.IsAvailable,
            IsSupervised = request.IsSupervised,
            SupervisionInfoAr = request.SupervisionInfoAr?.Trim() ?? string.Empty,
            UsageRequirementsAr = request.UsageRequirementsAr?.Trim() ?? string.Empty,
            CapabilitiesText = request.CapabilitiesText?.Trim(),
            ApplicationsText = request.ApplicationsText?.Trim(),
            IsDemoData = false,
            CreatedAt = DateTime.UtcNow
        };

        _db.Equipment.Add(equipment);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = equipment.Id }, new { equipment.Id });
    }

    [HttpPut("{id:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> Update(int id, EquipmentUpsertRequest request, CancellationToken ct)
    {
        var equipment = await _db.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && e.Facility.OwnerUserId == CurrentUserId, ct);
        if (equipment is null)
        {
            return NotFoundArabic("هذا الجهاز غير موجود أو لا يخص منشأتك.");
        }

        await ValidateLookupsAsync(request.CategoryId, request.SpecialtyId, ct);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        equipment.NameAr = request.NameAr.Trim();
        equipment.NameEn = request.NameEn?.Trim();
        equipment.DescriptionAr = request.DescriptionAr.Trim();
        equipment.CategoryId = request.CategoryId;
        equipment.SpecialtyId = request.SpecialtyId;
        equipment.IsAvailable = request.IsAvailable;
        equipment.IsSupervised = request.IsSupervised;
        equipment.SupervisionInfoAr = request.SupervisionInfoAr?.Trim() ?? string.Empty;
        equipment.UsageRequirementsAr = request.UsageRequirementsAr?.Trim() ?? string.Empty;
        equipment.CapabilitiesText = request.CapabilitiesText?.Trim();
        equipment.ApplicationsText = request.ApplicationsText?.Trim();

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var equipment = await _db.Equipment
            .Include(e => e.Images)
            .FirstOrDefaultAsync(e => e.Id == id && e.Facility.OwnerUserId == CurrentUserId, ct);
        if (equipment is null)
        {
            return NotFoundArabic("هذا الجهاز غير موجود أو لا يخص منشأتك.");
        }

        var storedUrls = equipment.Images.Select(i => i.ImageUrl).ToList();
        _db.EquipmentImages.RemoveRange(equipment.Images);
        _db.Equipment.Remove(equipment);
        await _db.SaveChangesAsync(ct);

        // Only after the row delete commits: a file whose row is still there must stay reachable.
        foreach (var url in storedUrls)
        {
            await DeleteStoredImageAsync(_images, url, ct);
        }

        return NoContent();
    }

    private async Task<int?> OwnFacilityIdAsync(CancellationToken ct) => await _db.Facilities
        .Where(f => f.OwnerUserId == CurrentUserId)
        .Select(f => (int?)f.Id)
        .FirstOrDefaultAsync(ct);

    private async Task ValidateLookupsAsync(int categoryId, int specialtyId, CancellationToken ct)
    {
        if (!await _db.EquipmentCategories.AnyAsync(c => c.Id == categoryId, ct))
        {
            ModelState.AddModelError("CategoryId", "فئة الجهاز غير صحيحة.");
        }

        if (!await _db.Specialties.AnyAsync(s => s.Id == specialtyId, ct))
        {
            ModelState.AddModelError("SpecialtyId", "التخصص غير صحيح.");
        }
    }
}

[ApiController]
[Route("api/provider/training")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderTrainingController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IProviderImageStore _images;

    public ProviderTrainingController(PractiMedDbContext db, IProviderImageStore images)
    {
        _db = db;
        _images = images;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var items = await _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Facility.OwnerUserId == CurrentUserId)
            .OrderByDescending(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.TitleAr,
                t.DescriptionAr,
                t.SpecialtyId,
                SpecialtyNameAr = t.Specialty.NameAr,
                t.IsAvailable,
                t.IsSupervised,
                t.DurationAr,
                t.PriceEgp,
                ImageCount = t.Images.Count
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var item = await _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Id == id && t.Facility.OwnerUserId == CurrentUserId)
            .Select(t => new
            {
                t.Id,
                t.TitleAr,
                t.TitleEn,
                t.DescriptionAr,
                t.SpecialtyId,
                t.LearningObjectivesText,
                t.SupervisionDetailsAr,
                t.RequirementsAr,
                t.DurationAr,
                t.ScheduleAr,
                t.AttendanceModeAr,
                t.CertificateInfoAr,
                t.IsAvailable,
                t.IsSupervised,
                t.PriceEgp,
                Images = t.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new { i.Id, i.ImageUrl, i.AltText, i.SortOrder })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        return item is null ? NotFoundArabic("هذه الفرصة التدريبية غير موجودة أو لا تخص منشأتك.") : Ok(item);
    }

    [HttpPost]
    [RequireAntiforgery]
    public async Task<IActionResult> Create(TrainingUpsertRequest request, CancellationToken ct)
    {
        var facilityId = await _db.Facilities
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => (int?)f.Id)
            .FirstOrDefaultAsync(ct);
        if (facilityId is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!await _db.Specialties.AnyAsync(s => s.Id == request.SpecialtyId, ct))
        {
            ModelState.AddModelError("SpecialtyId", "التخصص غير صحيح.");
            return ValidationProblem(ModelState);
        }

        var training = new TrainingOpportunity
        {
            TitleAr = request.TitleAr.Trim(),
            TitleEn = request.TitleEn?.Trim(),
            DescriptionAr = request.DescriptionAr.Trim(),
            FacilityId = facilityId.Value,
            SpecialtyId = request.SpecialtyId,
            LearningObjectivesText = request.LearningObjectivesText?.Trim(),
            SupervisionDetailsAr = request.SupervisionDetailsAr?.Trim() ?? string.Empty,
            RequirementsAr = request.RequirementsAr?.Trim() ?? string.Empty,
            DurationAr = request.DurationAr?.Trim(),
            ScheduleAr = request.ScheduleAr?.Trim(),
            AttendanceModeAr = request.AttendanceModeAr?.Trim(),
            CertificateInfoAr = request.CertificateInfoAr?.Trim(),
            IsAvailable = request.IsAvailable,
            IsSupervised = request.IsSupervised,
            PriceEgp = request.PriceEgp,
            IsDemoData = false,
            CreatedAt = DateTime.UtcNow
        };

        _db.TrainingOpportunities.Add(training);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = training.Id }, new { training.Id });
    }

    [HttpPut("{id:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> Update(int id, TrainingUpsertRequest request, CancellationToken ct)
    {
        var training = await _db.TrainingOpportunities
            .FirstOrDefaultAsync(t => t.Id == id && t.Facility.OwnerUserId == CurrentUserId, ct);
        if (training is null)
        {
            return NotFoundArabic("هذه الفرصة التدريبية غير موجودة أو لا تخص منشأتك.");
        }

        if (!await _db.Specialties.AnyAsync(s => s.Id == request.SpecialtyId, ct))
        {
            ModelState.AddModelError("SpecialtyId", "التخصص غير صحيح.");
            return ValidationProblem(ModelState);
        }

        training.TitleAr = request.TitleAr.Trim();
        training.TitleEn = request.TitleEn?.Trim();
        training.DescriptionAr = request.DescriptionAr.Trim();
        training.SpecialtyId = request.SpecialtyId;
        training.LearningObjectivesText = request.LearningObjectivesText?.Trim();
        training.SupervisionDetailsAr = request.SupervisionDetailsAr?.Trim() ?? string.Empty;
        training.RequirementsAr = request.RequirementsAr?.Trim() ?? string.Empty;
        training.DurationAr = request.DurationAr?.Trim();
        training.ScheduleAr = request.ScheduleAr?.Trim();
        training.AttendanceModeAr = request.AttendanceModeAr?.Trim();
        training.CertificateInfoAr = request.CertificateInfoAr?.Trim();
        training.IsAvailable = request.IsAvailable;
        training.IsSupervised = request.IsSupervised;
        training.PriceEgp = request.PriceEgp;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var training = await _db.TrainingOpportunities
            .Include(t => t.Images)
            .FirstOrDefaultAsync(t => t.Id == id && t.Facility.OwnerUserId == CurrentUserId, ct);
        if (training is null)
        {
            return NotFoundArabic("هذه الفرصة التدريبية غير موجودة أو لا تخص منشأتك.");
        }

        var storedUrls = training.Images.Select(i => i.ImageUrl).ToList();
        _db.TrainingImages.RemoveRange(training.Images);
        _db.TrainingOpportunities.Remove(training);
        await _db.SaveChangesAsync(ct);

        foreach (var url in storedUrls)
        {
            await DeleteStoredImageAsync(_images, url, ct);
        }

        return NoContent();
    }
}
