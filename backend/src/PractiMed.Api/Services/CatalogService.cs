using System.Linq.Expressions;
using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Plans;
using PractiMed.Api.Search;

namespace PractiMed.Api.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<GovernorateDto>> GetGovernoratesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SpecialtyDto>> GetSpecialtiesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<EquipmentCategoryDto>> GetEquipmentCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FacilityTypeDto>> GetFacilityTypesAsync(CancellationToken ct = default);

    Task<HomeOverviewDto> GetHomeOverviewAsync(CancellationToken ct = default);
    Task<PagedResultDto<FacilitySummaryDto>> GetFacilitiesAsync(FacilityQueryParams query, CancellationToken ct = default);
    Task<FacilityDetailDto?> GetFacilityByIdAsync(int id, CancellationToken ct = default);

    Task<PagedResultDto<EquipmentSummaryDto>> GetEquipmentAsync(EquipmentQueryParams query, CancellationToken ct = default);
    Task<EquipmentDetailDto?> GetEquipmentByIdAsync(int id, CancellationToken ct = default);

    Task<PagedResultDto<TrainingSummaryDto>> GetTrainingsAsync(TrainingQueryParams query, CancellationToken ct = default);
    Task<TrainingDetailDto?> GetTrainingByIdAsync(int id, CancellationToken ct = default);

    Task<SearchPageDto> SearchAsync(UnifiedSearchQueryParams query, CancellationToken ct = default);

    Task<IReadOnlyList<PromotedFacilityDto>> GetPromotedFacilitiesAsync(UnifiedSearchQueryParams query, CancellationToken ct = default);
}

public class CatalogService : ICatalogService
{
    /// <summary>Reference data changes with a deploy, not with a request, so a short cache is safe.</summary>
    private static readonly TimeSpan LookupCacheDuration = TimeSpan.FromMinutes(10);

    private readonly PractiMedDbContext _db;
    private readonly IMemoryCache _cache;

    public CatalogService(PractiMedDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    private async Task<IReadOnlyList<T>> CachedAsync<T>(
        string key,
        Func<Task<List<T>>> load,
        CancellationToken ct)
    {
        if (_cache.TryGetValue(key, out IReadOnlyList<T>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await load();
        _cache.Set<IReadOnlyList<T>>(key, items, LookupCacheDuration);
        return items;
    }

    private static readonly Expression<Func<Equipment, EquipmentSummaryDto>> EquipmentSummaryProjection = e =>
        new EquipmentSummaryDto(
            e.Id,
            e.NameAr,
            e.NameEn,
            e.FacilityId,
            e.Facility.NameAr,
            e.Facility.FacilityType.Code,
            e.Facility.FacilityType.NameAr,
            e.Facility.GovernorateId,
            e.Facility.Governorate.NameAr,
            e.Facility.CityArea,
            e.CategoryId,
            e.Category.NameAr,
            e.SpecialtyId,
            e.Specialty.NameAr,
            e.IsAvailable,
            e.AvailabilityLabelAr,
            e.IsSupervised,
            e.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
            e.IsDemoData,
            e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > DateTime.UtcNow)
        );

    private static readonly Expression<Func<TrainingOpportunity, TrainingSummaryDto>> TrainingSummaryProjection = t =>
        new TrainingSummaryDto(
            t.Id,
            t.TitleAr,
            t.TitleEn,
            t.FacilityId,
            t.Facility.NameAr,
            t.Facility.FacilityType.Code,
            t.Facility.FacilityType.NameAr,
            t.Facility.GovernorateId,
            t.Facility.Governorate.NameAr,
            t.Facility.CityArea,
            t.SpecialtyId,
            t.Specialty.NameAr,
            t.DurationAr,
            t.AttendanceModeAr,
            t.CertificateInfoAr,
            t.IsAvailable,
            t.IsSupervised,
            t.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
            t.IsDemoData,
            t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > DateTime.UtcNow),
            t.IsPromoted && t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > DateTime.UtcNow),
            t.PriceEgp
        );

    public Task<IReadOnlyList<GovernorateDto>> GetGovernoratesAsync(CancellationToken ct = default) =>
        CachedAsync("lookup:governorates", async () => await _db.Governorates
            .AsNoTracking()
            .OrderBy(g => g.SortOrder)
            .Select(g => new GovernorateDto(g.Id, g.NameAr, g.NameEn, g.SortOrder))
            .ToListAsync(ct), ct);

    public Task<IReadOnlyList<SpecialtyDto>> GetSpecialtiesAsync(CancellationToken ct = default) =>
        CachedAsync("lookup:specialties", async () => await _db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => new SpecialtyDto(s.Id, s.NameAr, s.NameEn, s.Slug, s.IconName, s.SortOrder))
            .ToListAsync(ct), ct);

    public Task<IReadOnlyList<EquipmentCategoryDto>> GetEquipmentCategoriesAsync(CancellationToken ct = default) =>
        CachedAsync("lookup:categories", async () => await _db.EquipmentCategories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new EquipmentCategoryDto(c.Id, c.NameAr, c.NameEn, c.Slug))
            .ToListAsync(ct), ct);

    public Task<IReadOnlyList<FacilityTypeDto>> GetFacilityTypesAsync(CancellationToken ct = default) =>
        CachedAsync("lookup:facility-types", async () => await _db.FacilityTypes
            .AsNoTracking()
            .OrderBy(ft => ft.Id)
            .Select(ft => new FacilityTypeDto(ft.Id, ft.Code, ft.NameAr, ft.NameEn))
            .ToListAsync(ct), ct);

    public async Task<HomeOverviewDto> GetHomeOverviewAsync(CancellationToken ct = default)
    {
        var specialties = await GetSpecialtiesAsync(ct);

        var featuredTrainings = await _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved" && t.IsAvailable)
            .OrderBy(t => t.Id)
            .Take(3)
            .Select(TrainingSummaryProjection)
            .ToListAsync(ct);

        var featuredEquipment = await _db.Equipment
            .AsNoTracking()
            .Where(e => e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved" && e.IsAvailable)
            .OrderBy(e => e.Id)
            .Take(3)
            .Select(EquipmentSummaryProjection)
            .ToListAsync(ct);

        var facilitiesCount = await _db.Facilities
            .CountAsync(f => f.IsActive && f.ApprovalStatus == "Approved", ct);
        var equipmentCount = await _db.Equipment
            .CountAsync(e => e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved", ct);
        var trainingCount = await _db.TrainingOpportunities
            .CountAsync(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved", ct);

        return new HomeOverviewDto(
            specialties,
            featuredTrainings,
            featuredEquipment,
            facilitiesCount,
            equipmentCount,
            trainingCount
        );
    }

    public async Task<PagedResultDto<FacilitySummaryDto>> GetFacilitiesAsync(FacilityQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.Facilities
            .AsNoTracking()
            .Where(f => f.IsActive && f.ApprovalStatus == "Approved");

        var facilitySearch = SearchPredicates.Build<Facility>(
            query.Q,
            f => f.NameAr,
            f => f.NameEn,
            f => f.DescriptionAr,
            f => f.CityArea,
            f => f.Address,
            f => f.Governorate.NameAr,
            f => f.FacilityType.NameAr);

        if (facilitySearch is not null)
        {
            baseQuery = baseQuery.Where(facilitySearch);
        }

        if (query.GovernorateId.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.GovernorateId == query.GovernorateId.Value);
        }

        if (query.FacilityTypeId.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.FacilityTypeId == query.FacilityTypeId.Value);
        }

        if (query.SpecialtyId.HasValue)
        {
            var specId = query.SpecialtyId.Value;
            baseQuery = baseQuery.Where(f =>
                f.Equipment.Any(e => e.SpecialtyId == specId) ||
                f.TrainingOpportunities.Any(t => t.SpecialtyId == specId));
        }

        var totalCount = await baseQuery.CountAsync(ct);
        page = ClampPage(page, totalCount, pageSize);

        // A Gold facility is listed above the Free ones, and within each group the order is the id,
        // so the paid accounts are the first thing a visitor sees on the list.
        var now = DateTime.UtcNow;
        var items = await baseQuery
            .OrderByDescending(f => f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now))
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FacilitySummaryDto(
                f.Id,
                f.NameAr,
                f.NameEn,
                f.FacilityType.Code,
                f.FacilityType.NameAr,
                f.GovernorateId,
                f.Governorate.NameAr,
                f.CityArea,
                f.Address,
                f.Images.OrderByDescending(i => i.IsCover).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                f.IsDemoData,
                f.Equipment.Count,
                f.TrainingOpportunities.Count,
                f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > DateTime.UtcNow),
                f.Specialties.Select(s => s.Specialty.NameAr).ToList()
            ))
            .ToListAsync(ct);

        return CreatePagedResult(items, totalCount, page, pageSize);
    }

    public async Task<FacilityDetailDto?> GetFacilityByIdAsync(int id, CancellationToken ct = default)
    {
        var facility = await _db.Facilities
            .AsNoTracking()
            .Include(f => f.FacilityType)
            .Include(f => f.Governorate)
            .Include(f => f.Contact)
            .Include(f => f.Images)
            .Include(f => f.Equipment).ThenInclude(e => e.Category)
            .Include(f => f.Equipment).ThenInclude(e => e.Specialty)
            .Include(f => f.Equipment).ThenInclude(e => e.Images)
            .Include(f => f.TrainingOpportunities).ThenInclude(t => t.Specialty)
            .Include(f => f.TrainingOpportunities).ThenInclude(t => t.Images)
            .FirstOrDefaultAsync(f => f.Id == id && f.IsActive && f.ApprovalStatus == "Approved", ct);

        if (facility is null)
        {
            return null;
        }

        var specialties = facility.Equipment.Select(e => e.Specialty.NameAr)
            .Concat(facility.TrainingOpportunities.Select(t => t.Specialty.NameAr))
            .Distinct()
            .ToList();

        var equipmentDtos = facility.Equipment
            .OrderBy(e => e.Id)
            .Select(e => new EquipmentSummaryDto(
                e.Id,
                e.NameAr,
                e.NameEn,
                facility.Id,
                facility.NameAr,
                facility.FacilityType.Code,
                facility.FacilityType.NameAr,
                facility.GovernorateId,
                facility.Governorate.NameAr,
                facility.CityArea,
                e.CategoryId,
                e.Category.NameAr,
                e.SpecialtyId,
                e.Specialty.NameAr,
                e.IsAvailable,
                e.AvailabilityLabelAr,
                e.IsSupervised,
                e.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                e.IsDemoData
            ))
            .ToList();

        var trainingDtos = facility.TrainingOpportunities
            .OrderBy(t => t.Id)
            .Select(t => new TrainingSummaryDto(
                t.Id,
                t.TitleAr,
                t.TitleEn,
                facility.Id,
                facility.NameAr,
                facility.FacilityType.Code,
                facility.FacilityType.NameAr,
                facility.GovernorateId,
                facility.Governorate.NameAr,
                facility.CityArea,
                t.SpecialtyId,
                t.Specialty.NameAr,
                t.DurationAr,
                t.AttendanceModeAr,
                t.CertificateInfoAr,
                t.IsAvailable,
                t.IsSupervised,
                t.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                t.IsDemoData,
                false,
                false,
                t.PriceEgp
            ))
            .ToList();

        return new FacilityDetailDto(
            facility.Id,
            facility.NameAr,
            facility.NameEn,
            facility.DescriptionAr,
            facility.DescriptionEn,
            facility.FacilityType.Code,
            facility.FacilityType.NameAr,
            facility.GovernorateId,
            facility.Governorate.NameAr,
            facility.CityArea,
            facility.Address,
            facility.WorkingHours,
            facility.SupervisionPolicyAr,
            facility.IsDemoData,
            MapContact(facility.Contact),
            facility.Images.OrderByDescending(i => i.IsCover).ThenBy(i => i.SortOrder)
                .Select(i => new MediaImageDto(i.Id, i.ImageUrl, i.AltText, i.IsCover))
                .ToList(),
            specialties,
            equipmentDtos,
            trainingDtos,
            PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt),
            facility.HighlightsAr
        );
    }

    public async Task<PagedResultDto<EquipmentSummaryDto>> GetEquipmentAsync(EquipmentQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.Equipment
            .AsNoTracking()
            .Where(e => e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved");

        var equipmentSearch = SearchPredicates.Build<Equipment>(
            query.Q,
            e => e.NameAr,
            e => e.NameEn,
            e => e.DescriptionAr,
            e => e.CapabilitiesText,
            e => e.ApplicationsText,
            e => e.Specialty.NameAr,
            e => e.Category.NameAr,
            e => e.Facility.NameAr,
            e => e.Facility.FacilityType.NameAr,
            e => e.Facility.Governorate.NameAr,
            e => e.Facility.CityArea);

        if (equipmentSearch is not null)
        {
            baseQuery = baseQuery.Where(equipmentSearch);
        }

        if (query.GovernorateId.HasValue) baseQuery = baseQuery.Where(e => e.Facility.GovernorateId == query.GovernorateId.Value);
        if (query.SpecialtyId.HasValue) baseQuery = baseQuery.Where(e => e.SpecialtyId == query.SpecialtyId.Value);
        if (query.CategoryId.HasValue) baseQuery = baseQuery.Where(e => e.CategoryId == query.CategoryId.Value);
        if (query.FacilityTypeId.HasValue) baseQuery = baseQuery.Where(e => e.Facility.FacilityTypeId == query.FacilityTypeId.Value);
        if (query.AvailableOnly == true) baseQuery = baseQuery.Where(e => e.IsAvailable);
        if (query.SupervisedOnly == true) baseQuery = baseQuery.Where(e => e.IsSupervised);

        // A Gold facility's equipment leads the list whatever the chosen sort is, the same rule the
        // facility list follows; the sort only orders within each group.
        var goldNow = DateTime.UtcNow;
        var byGoldEquipment = baseQuery
            .OrderByDescending(e => e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > goldNow));

        baseQuery = query.Sort switch
        {
            "newest" => byGoldEquipment.ThenByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id),
            "name" => byGoldEquipment.ThenBy(e => e.NameAr),
            _ => byGoldEquipment.ThenBy(e => e.Id)
        };

        var totalCount = await baseQuery.CountAsync(ct);
        page = ClampPage(page, totalCount, pageSize);
        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(EquipmentSummaryProjection)
            .ToListAsync(ct);

        return CreatePagedResult(items, totalCount, page, pageSize);
    }

    public async Task<EquipmentDetailDto?> GetEquipmentByIdAsync(int id, CancellationToken ct = default)
    {
        var eq = await _db.Equipment
            .AsNoTracking()
            .Include(e => e.Facility).ThenInclude(f => f.FacilityType)
            .Include(e => e.Facility).ThenInclude(f => f.Governorate)
            .Include(e => e.Facility).ThenInclude(f => f.Contact)
            .Include(e => e.Category)
            .Include(e => e.Specialty)
            .Include(e => e.Images)
            .FirstOrDefaultAsync(e => e.Id == id && e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved", ct);

        if (eq is null)
        {
            return null;
        }

        var related = await _db.Equipment
            .AsNoTracking()
            .Where(e => e.Id != eq.Id && e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved")
            .OrderByDescending(e => e.SpecialtyId == eq.SpecialtyId)
            .ThenBy(e => e.Id)
            .Take(3)
            .Select(EquipmentSummaryProjection)
            .ToListAsync(ct);

        return new EquipmentDetailDto(
            eq.Id,
            eq.NameAr,
            eq.NameEn,
            eq.DescriptionAr,
            eq.FacilityId,
            eq.Facility.NameAr,
            eq.Facility.FacilityType.NameAr,
            eq.Facility.Governorate.NameAr,
            eq.Facility.CityArea,
            eq.Facility.Address,
            eq.CategoryId,
            eq.Category.NameAr,
            eq.SpecialtyId,
            eq.Specialty.NameAr,
            eq.IsAvailable,
            eq.AvailabilityLabelAr,
            eq.IsSupervised,
            eq.SupervisionInfoAr,
            eq.UsageRequirementsAr,
            SplitLines(eq.CapabilitiesText),
            SplitLines(eq.ApplicationsText),
            MapContact(eq.Facility.Contact),
            eq.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder)
                .Select(i => new MediaImageDto(i.Id, i.ImageUrl, i.AltText, i.IsPrimary))
                .ToList(),
            related,
            eq.IsDemoData,
            PlanPolicy.IsGoldActive(eq.Facility.Plan, eq.Facility.PlanExpiresAt)
        );
    }

    public async Task<PagedResultDto<TrainingSummaryDto>> GetTrainingsAsync(TrainingQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved");

        var trainingSearch = SearchPredicates.Build<TrainingOpportunity>(
            query.Q,
            t => t.TitleAr,
            t => t.TitleEn,
            t => t.DescriptionAr,
            t => t.EquipmentCoveredAr,
            t => t.LearningObjectivesText,
            t => t.Specialty.NameAr,
            t => t.Facility.NameAr,
            t => t.Facility.FacilityType.NameAr,
            t => t.Facility.Governorate.NameAr,
            t => t.Facility.CityArea);

        if (trainingSearch is not null)
        {
            baseQuery = baseQuery.Where(trainingSearch);
        }

        if (query.GovernorateId.HasValue) baseQuery = baseQuery.Where(t => t.Facility.GovernorateId == query.GovernorateId.Value);
        if (query.SpecialtyId.HasValue) baseQuery = baseQuery.Where(t => t.SpecialtyId == query.SpecialtyId.Value);
        if (query.FacilityTypeId.HasValue) baseQuery = baseQuery.Where(t => t.Facility.FacilityTypeId == query.FacilityTypeId.Value);
        if (query.AvailableOnly == true) baseQuery = baseQuery.Where(t => t.IsAvailable);
        if (query.SupervisedOnly == true) baseQuery = baseQuery.Where(t => t.IsSupervised);

        var goldNowTraining = DateTime.UtcNow;
        var byGoldTraining = baseQuery
            .OrderByDescending(t => t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > goldNowTraining));

        baseQuery = query.Sort switch
        {
            "newest" => byGoldTraining.ThenByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id),
            "name" => baseQuery.OrderBy(t => t.TitleAr),
            _ => baseQuery.OrderBy(t => t.Id)
        };

        var totalCount = await baseQuery.CountAsync(ct);
        page = ClampPage(page, totalCount, pageSize);
        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(TrainingSummaryProjection)
            .ToListAsync(ct);

        return CreatePagedResult(items, totalCount, page, pageSize);
    }

    public async Task<TrainingDetailDto?> GetTrainingByIdAsync(int id, CancellationToken ct = default)
    {
        var tr = await _db.TrainingOpportunities
            .AsNoTracking()
            .Include(t => t.Facility).ThenInclude(f => f.FacilityType)
            .Include(t => t.Facility).ThenInclude(f => f.Governorate)
            .Include(t => t.Facility).ThenInclude(f => f.Contact)
            .Include(t => t.Specialty)
            .Include(t => t.Images)
            .FirstOrDefaultAsync(t => t.Id == id && t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved", ct);

        if (tr is null)
        {
            return null;
        }

        var related = await _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Id != tr.Id && t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved")
            .OrderByDescending(t => t.SpecialtyId == tr.SpecialtyId)
            .ThenBy(t => t.Id)
            .Take(3)
            .Select(TrainingSummaryProjection)
            .ToListAsync(ct);

        return new TrainingDetailDto(
            tr.Id,
            tr.TitleAr,
            tr.TitleEn,
            tr.DescriptionAr,
            tr.FacilityId,
            tr.Facility.NameAr,
            tr.Facility.FacilityType.NameAr,
            tr.Facility.Governorate.NameAr,
            tr.Facility.CityArea,
            tr.Facility.Address,
            tr.SpecialtyId,
            tr.Specialty.NameAr,
            tr.EquipmentCoveredAr,
            SplitLines(tr.LearningObjectivesText),
            tr.SupervisionDetailsAr,
            tr.RequirementsAr,
            tr.DurationAr,
            tr.ScheduleAr,
            tr.AttendanceModeAr,
            tr.CertificateInfoAr,
            tr.IsAvailable,
            tr.IsSupervised,
            MapContact(tr.Facility.Contact),
            tr.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder)
                .Select(i => new MediaImageDto(i.Id, i.ImageUrl, i.AltText, i.IsPrimary))
                .ToList(),
            related,
            tr.IsDemoData,
            PlanPolicy.IsGoldActive(tr.Facility.Plan, tr.Facility.PlanExpiresAt),
            tr.PriceEgp
        );
    }

    public async Task<SearchPageDto> SearchAsync(UnifiedSearchQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;
        var type = (query.Type ?? "all").ToLowerInvariant();
        var sort = NormalizeSort(query.Sort);

        // Facilities are their own mode: the visitor picks «المعامل» and gets facility cards, not the
        // courses and equipment inside them.
        if (type == "facilities")
        {
            var facilityPage = await SearchFacilitiesAsync(query, ct);
            return facilityPage;
        }

        var includeTraining = type is "all" or "training" && !query.CategoryId.HasValue;
        var includeEquipment = type is "all" or "equipment";

        IQueryable<TrainingOpportunity>? tq = null;
        IQueryable<Equipment>? eq = null;

        if (includeTraining)
        {
            tq = _db.TrainingOpportunities
                .AsNoTracking()
                .Where(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved");

            var trainingSearch = SearchPredicates.Build<TrainingOpportunity>(
                query.Q,
                t => t.TitleAr,
                t => t.TitleEn,
                t => t.DescriptionAr,
                t => t.EquipmentCoveredAr,
                t => t.LearningObjectivesText,
                t => t.Specialty.NameAr,
                t => t.Facility.NameAr,
                t => t.Facility.FacilityType.NameAr,
                t => t.Facility.Governorate.NameAr,
                t => t.Facility.CityArea);

            if (trainingSearch is not null)
            {
                tq = tq.Where(trainingSearch);
            }
            if (query.GovernorateId.HasValue) tq = tq.Where(t => t.Facility.GovernorateId == query.GovernorateId.Value);
            if (query.SpecialtyId.HasValue) tq = tq.Where(t => t.SpecialtyId == query.SpecialtyId.Value);
            if (query.FacilityTypeId.HasValue) tq = tq.Where(t => t.Facility.FacilityTypeId == query.FacilityTypeId.Value);
            if (query.AvailableOnly == true) tq = tq.Where(t => t.IsAvailable);
            if (query.SupervisedOnly == true) tq = tq.Where(t => t.IsSupervised);
        }

        if (includeEquipment)
        {
            eq = _db.Equipment
                .AsNoTracking()
                .Where(e => e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved");

            var equipmentSearch = SearchPredicates.Build<Equipment>(
                query.Q,
                e => e.NameAr,
                e => e.NameEn,
                e => e.DescriptionAr,
                e => e.CapabilitiesText,
                e => e.ApplicationsText,
                e => e.Specialty.NameAr,
                e => e.Category.NameAr,
                e => e.Facility.NameAr,
                e => e.Facility.FacilityType.NameAr,
                e => e.Facility.Governorate.NameAr,
                e => e.Facility.CityArea);

            if (equipmentSearch is not null)
            {
                eq = eq.Where(equipmentSearch);
            }
            if (query.GovernorateId.HasValue) eq = eq.Where(e => e.Facility.GovernorateId == query.GovernorateId.Value);
            if (query.SpecialtyId.HasValue) eq = eq.Where(e => e.SpecialtyId == query.SpecialtyId.Value);
            if (query.CategoryId.HasValue) eq = eq.Where(e => e.CategoryId == query.CategoryId.Value);
            if (query.FacilityTypeId.HasValue) eq = eq.Where(e => e.Facility.FacilityTypeId == query.FacilityTypeId.Value);
            if (query.AvailableOnly == true) eq = eq.Where(e => e.IsAvailable);
            if (query.SupervisedOnly == true) eq = eq.Where(e => e.IsSupervised);
        }

        var trainingCount = tq is not null ? await tq.CountAsync(ct) : 0;
        var equipmentCount = eq is not null ? await eq.CountAsync(ct) : 0;
        var totalCount = trainingCount + equipmentCount;

        if (totalCount == 0)
        {
            // An empty organic page still shows the promoted block on page one: a Gold facility that
            // matches the query is a real answer even when no training or equipment matched.
            var promotedOnly = page == 1
                ? await GetPromotedFacilitiesAsync(query, ct)
                : Array.Empty<PromotedFacilityDto>();
            return new SearchPageDto(Array.Empty<SearchResultItemDto>(), 0, page, pageSize, 0, promotedOnly);
        }

        page = ClampPage(page, totalCount, pageSize);

        if (sort == "name")
        {
            // Alphabetical order here means Arabic order, so the ordering keys are read from each
            // source and sorted with the Arabic culture comparer instead of trusting the database
            // collation, then the page of records is fetched by key. Two plain queries, no set
            // operation across a projection (which EF cannot order).
            var trainingKeys = tq is null
                ? new List<SearchOrderKey>()
                : await tq.Select(t => new SearchOrderKey { ItemType = "training", Id = t.Id, TitleAr = t.TitleAr })
                    .ToListAsync(ct);

            var equipmentKeys = eq is null
                ? new List<SearchOrderKey>()
                : await eq.Select(e => new SearchOrderKey { ItemType = "equipment", Id = e.Id, TitleAr = e.NameAr })
                    .ToListAsync(ct);

            var orderedKeys = trainingKeys.Concat(equipmentKeys).ToList();
            orderedKeys.Sort(CompareSearchKeys);

            var pageKeys = orderedKeys.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            var orderedRows = await LoadSearchRowsAsync(tq, eq, pageKeys, ct);

            return await BuildSearchPageAsync(orderedRows, totalCount, page, pageSize, query, ct);
        }

        // Order: every Gold result leads the page, across both types, then the Free ones. A keyword
        // search does not rank by a score here, so two results that both match are equally relevant
        // and Gold is the tie-break; the type order he picks only decides inside each group.
        var goldNow = DateTime.UtcNow;

        var goldTrainingKeys = tq is null
            ? new List<SearchOrderKey>()
            : await tq
                .OrderByDescending(t => t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > goldNow))
                .ThenBy(t => t.Id)
                .Select(t => new SearchOrderKey
                {
                    ItemType = "training",
                    Id = t.Id,
                    IsGold = t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > goldNow)
                })
                .ToListAsync(ct);

        var goldEquipmentKeys = eq is null
            ? new List<SearchOrderKey>()
            : await eq
                .OrderByDescending(e => e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > goldNow))
                .ThenBy(e => e.Id)
                .Select(e => new SearchOrderKey
                {
                    ItemType = "equipment",
                    Id = e.Id,
                    IsGold = e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > goldNow)
                })
                .ToListAsync(ct);

        var goldTypeOrdered = sort == "equipment-first"
            ? goldEquipmentKeys.Concat(goldTrainingKeys).ToList()
            : goldTrainingKeys.Concat(goldEquipmentKeys).ToList();

        var goldFirstKeys = goldTypeOrdered.Where(k => k.IsGold)
            .Concat(goldTypeOrdered.Where(k => !k.IsGold))
            .ToList();

        var goldPageKeys = goldFirstKeys.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var goldOrderedRows = await LoadSearchRowsAsync(tq, eq, goldPageKeys, ct);
        return await BuildSearchPageAsync(goldOrderedRows, totalCount, page, pageSize, query, ct);
    }

    /// <summary>A Gold facility's records lead the search results; the id only breaks ties inside a group.</summary>
    private static IOrderedQueryable<Equipment> OrderEquipmentForSearch(IQueryable<Equipment> source)
    {
        var now = DateTime.UtcNow;
        return source
            .OrderByDescending(e => e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > now))
            .ThenBy(e => e.Id);
    }

    private static IOrderedQueryable<TrainingOpportunity> OrderTrainingForSearch(IQueryable<TrainingOpportunity> source)
    {
        var now = DateTime.UtcNow;
        return source
            .OrderByDescending(t => t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > now))
            .ThenBy(t => t.Id);
    }

    private async Task<SearchPageDto> BuildSearchPageAsync(
        IReadOnlyList<SearchResultItemDto> items,
        int totalCount,
        int page,
        int pageSize,
        UnifiedSearchQueryParams query,
        CancellationToken ct)
    {
        var featured = page == 1
            ? await GetPromotedFacilitiesAsync(query, ct)
            : Array.Empty<PromotedFacilityDto>();

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new SearchPageDto(items, totalCount, page, pageSize, totalPages, featured);
    }

    /// <summary>
    /// Facility mode: the same search box and the filters that mean something for a facility
    /// (governorate, specialty, type), with Gold facilities above the Free ones exactly as in the
    /// course and equipment results.
    /// </summary>
    private async Task<SearchPageDto> SearchFacilitiesAsync(UnifiedSearchQueryParams query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.Facilities
            .AsNoTracking()
            .Where(f => f.IsActive && f.ApprovalStatus == "Approved");

        var facilitySearch = SearchPredicates.Build<Facility>(
            query.Q,
            f => f.NameAr,
            f => f.NameEn,
            f => f.DescriptionAr,
            f => f.CityArea,
            f => f.Address,
            f => f.Governorate.NameAr,
            f => f.FacilityType.NameAr);

        if (facilitySearch is not null)
        {
            baseQuery = baseQuery.Where(facilitySearch);
        }

        if (query.GovernorateId.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.GovernorateId == query.GovernorateId.Value);
        }

        if (query.FacilityTypeId.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.FacilityTypeId == query.FacilityTypeId.Value);
        }

        if (query.SpecialtyId.HasValue)
        {
            var specialtyId = query.SpecialtyId.Value;
            baseQuery = baseQuery.Where(f =>
                f.Specialties.Any(s => s.SpecialtyId == specialtyId)
                || f.Equipment.Any(e => e.SpecialtyId == specialtyId)
                || f.TrainingOpportunities.Any(t => t.SpecialtyId == specialtyId));
        }

        var totalCount = await baseQuery.CountAsync(ct);
        page = ClampPage(page, totalCount, pageSize);

        var now = DateTime.UtcNow;
        var facilities = await baseQuery
            .OrderByDescending(f => f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now))
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FacilitySummaryDto(
                f.Id,
                f.NameAr,
                f.NameEn,
                f.FacilityType.Code,
                f.FacilityType.NameAr,
                f.GovernorateId,
                f.Governorate.NameAr,
                f.CityArea,
                f.Address,
                f.Images.OrderByDescending(i => i.IsCover).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                f.IsDemoData,
                f.Equipment.Count,
                f.TrainingOpportunities.Count,
                f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now),
                f.Specialties.Select(s => s.Specialty.NameAr).ToList()))
            .ToListAsync(ct);

        var featured = page == 1
            ? await GetPromotedFacilitiesAsync(query, ct)
            : Array.Empty<PromotedFacilityDto>();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new SearchPageDto(
            Array.Empty<SearchResultItemDto>(),
            totalCount,
            page,
            pageSize,
            totalPages,
            featured,
            facilities);
    }

    /// <summary>
    /// The promoted block: at most two Gold facilities that match the same filters as the organic
    /// results, ordered by a seed that changes daily so no facility sits first every day. It is a
    /// separate query, so the organic order, count and pagination are untouched.
    /// </summary>
    public async Task<IReadOnlyList<PromotedFacilityDto>> GetPromotedFacilitiesAsync(
        UnifiedSearchQueryParams query,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var promoted = _db.Facilities.AsNoTracking()
            .Where(f => f.IsActive
                && f.ApprovalStatus == "Approved"
                && f.Plan == PlanPolicy.Gold
                && (f.PlanExpiresAt == null || f.PlanExpiresAt > now));

        var facilitySearch = SearchPredicates.Build<Facility>(
            query.Q,
            f => f.NameAr,
            f => f.NameEn,
            f => f.DescriptionAr,
            f => f.CityArea,
            f => f.Address,
            f => f.Governorate.NameAr,
            f => f.FacilityType.NameAr);

        if (facilitySearch is not null)
        {
            promoted = promoted.Where(facilitySearch);
        }

        if (query.GovernorateId.HasValue)
        {
            promoted = promoted.Where(f => f.GovernorateId == query.GovernorateId.Value);
        }

        if (query.FacilityTypeId.HasValue)
        {
            promoted = promoted.Where(f => f.FacilityTypeId == query.FacilityTypeId.Value);
        }

        if (query.SpecialtyId.HasValue)
        {
            var specialtyId = query.SpecialtyId.Value;
            promoted = promoted.Where(f =>
                f.Equipment.Any(e => e.SpecialtyId == specialtyId) ||
                f.TrainingOpportunities.Any(t => t.SpecialtyId == specialtyId));
        }

        // Every paid Gold facility that matches the filters appears here, not a fixed pair: the rail
        // grows with the number of Gold accounts. The daily seed only changes the order, so no
        // facility sits first every day.
        var seed = DateOnly.FromDateTime(now).DayNumber % 997;

        return await promoted
            .OrderBy(f => (f.Id + seed) % 997)
            .ThenBy(f => f.Id)
            .Select(f => new PromotedFacilityDto(
                f.Id,
                f.NameAr,
                f.FacilityType.NameAr,
                f.Governorate.NameAr,
                f.CityArea,
                f.Images.OrderByDescending(i => i.IsCover).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
                "إعلان"))
            .ToListAsync(ct);
    }

    private static IQueryable<SearchResultItemDto> ProjectTrainingSearch(IQueryable<TrainingOpportunity> query) =>
        query.Select(t => new SearchResultItemDto(
            "training",
            t.Id,
            t.TitleAr,
            t.Specialty.NameAr,
            t.SpecialtyId,
            null,
            null,
            t.FacilityId,
            t.Facility.NameAr,
            t.Facility.FacilityType.NameAr,
            t.Facility.GovernorateId,
            t.Facility.Governorate.NameAr,
            t.Facility.CityArea,
            t.IsSupervised ? "متاح تحت إشراف" : "تدريب عملي",
            t.DurationAr,
            t.IsAvailable,
            t.IsSupervised,
            t.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
            t.IsDemoData,
            t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > DateTime.UtcNow),
            t.IsPromoted && t.Facility.Plan == PlanPolicy.Gold && (t.Facility.PlanExpiresAt == null || t.Facility.PlanExpiresAt > DateTime.UtcNow),
            t.PriceEgp
        ));

    private static IQueryable<SearchResultItemDto> ProjectEquipmentSearch(IQueryable<Equipment> query) =>
        query.Select(e => new SearchResultItemDto(
            "equipment",
            e.Id,
            e.NameAr,
            e.Specialty.NameAr,
            e.SpecialtyId,
            e.CategoryId,
            e.Category.NameAr,
            e.FacilityId,
            e.Facility.NameAr,
            e.Facility.FacilityType.NameAr,
            e.Facility.GovernorateId,
            e.Facility.Governorate.NameAr,
            e.Facility.CityArea,
            e.AvailabilityLabelAr,
            null,
            e.IsAvailable,
            e.IsSupervised,
            e.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault(),
            e.IsDemoData,
            e.Facility.Plan == PlanPolicy.Gold && (e.Facility.PlanExpiresAt == null || e.Facility.PlanExpiresAt > DateTime.UtcNow),
            false
        ));

    private static FacilityContactDto? MapContact(FacilityContact? c)
    {
        if (c is null) return null;
        return new FacilityContactDto(
            string.IsNullOrWhiteSpace(c.PhoneNumber) ? null : c.PhoneNumber.Trim(),
            string.IsNullOrWhiteSpace(c.WhatsAppNumber) ? null : c.WhatsAppNumber.Trim(),
            string.IsNullOrWhiteSpace(c.Email) ? null : c.Email.Trim(),
            string.IsNullOrWhiteSpace(c.Website) ? null : c.Website.Trim()
        );
    }

    private static IReadOnlyList<string> SplitLines(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>The minimum a record needs for alphabetical ordering: what it is, which row, and its name.</summary>
    private sealed class SearchOrderKey
    {
        public string ItemType { get; init; } = string.Empty;
        public int Id { get; init; }
        public string TitleAr { get; init; } = string.Empty;
        public bool IsGold { get; init; }
    }

    private static readonly StringComparer ArabicTitleComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("ar-EG"), ignoreCase: true);

    private static int CompareSearchKeys(SearchOrderKey left, SearchOrderKey right)
    {
        var byTitle = ArabicTitleComparer.Compare(left.TitleAr, right.TitleAr);
        if (byTitle != 0)
        {
            return byTitle;
        }

        var byType = string.CompareOrdinal(left.ItemType, right.ItemType);
        return byType != 0 ? byType : left.Id.CompareTo(right.Id);
    }

    /// <summary>Fetches the records for one page of ordering keys and restores the key order.</summary>
    private async Task<List<SearchResultItemDto>> LoadSearchRowsAsync(
        IQueryable<TrainingOpportunity>? trainings,
        IQueryable<Equipment>? equipment,
        IReadOnlyList<SearchOrderKey> pageKeys,
        CancellationToken ct)
    {
        var rows = new List<SearchResultItemDto>(pageKeys.Count);
        if (pageKeys.Count == 0)
        {
            return rows;
        }

        var trainingIds = pageKeys.Where(k => k.ItemType == "training").Select(k => k.Id).ToList();
        var equipmentIds = pageKeys.Where(k => k.ItemType == "equipment").Select(k => k.Id).ToList();

        if (trainings is not null && trainingIds.Count > 0)
        {
            rows.AddRange(await ProjectTrainingSearch(trainings.Where(t => trainingIds.Contains(t.Id))).ToListAsync(ct));
        }

        if (equipment is not null && equipmentIds.Count > 0)
        {
            rows.AddRange(await ProjectEquipmentSearch(equipment.Where(e => equipmentIds.Contains(e.Id))).ToListAsync(ct));
        }

        var positions = new Dictionary<(string, int), int>();
        for (var i = 0; i < pageKeys.Count; i++)
        {
            positions[(pageKeys[i].ItemType, pageKeys[i].Id)] = i;
        }

        rows.Sort((left, right) =>
            positions[(left.ItemType, left.Id)].CompareTo(positions[(right.ItemType, right.Id)]));

        return rows;
    }

    private static IQueryable<SearchResultItemDto> Combine(
        IQueryable<TrainingOpportunity>? trainings,
        IQueryable<Equipment>? equipment)
    {
        if (trainings is not null && equipment is not null)
        {
            return ProjectTrainingSearch(trainings).Concat(ProjectEquipmentSearch(equipment));
        }

        return trainings is not null
            ? ProjectTrainingSearch(trainings)
            : ProjectEquipmentSearch(equipment!);
    }

    private static string NormalizeSort(string? sort) => sort?.Trim().ToLowerInvariant() switch
    {
        "name" => "name",
        "equipment-first" => "equipment-first",
        _ => "training-first"
    };

    /// <summary>Keeps a page number inside the real range so an out-of-range page never shows an empty list.</summary>
    private static int ClampPage(int page, int totalCount, int pageSize)
    {
        if (page < 1 || pageSize <= 0 || totalCount <= 0)
        {
            return 1;
        }

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return page > totalPages ? Math.Max(1, totalPages) : page;
    }

    private static PagedResultDto<T> CreatePagedResult<T>(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResultDto<T>(items, totalCount, page, pageSize, totalPages);
    }
}
