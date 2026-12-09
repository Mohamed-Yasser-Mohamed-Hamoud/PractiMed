using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;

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

    Task<PagedResultDto<SearchResultItemDto>> SearchAsync(UnifiedSearchQueryParams query, CancellationToken ct = default);
}

public class CatalogService : ICatalogService
{
    private readonly PractiMedDbContext _db;

    public CatalogService(PractiMedDbContext db)
    {
        _db = db;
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
            e.IsDemoData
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
            t.IsDemoData
        );

    public async Task<IReadOnlyList<GovernorateDto>> GetGovernoratesAsync(CancellationToken ct = default)
    {
        return await _db.Governorates
            .AsNoTracking()
            .OrderBy(g => g.SortOrder)
            .Select(g => new GovernorateDto(g.Id, g.NameAr, g.NameEn, g.SortOrder))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SpecialtyDto>> GetSpecialtiesAsync(CancellationToken ct = default)
    {
        return await _db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => new SpecialtyDto(s.Id, s.NameAr, s.NameEn, s.Slug, s.IconName, s.SortOrder))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EquipmentCategoryDto>> GetEquipmentCategoriesAsync(CancellationToken ct = default)
    {
        return await _db.EquipmentCategories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new EquipmentCategoryDto(c.Id, c.NameAr, c.NameEn, c.Slug))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FacilityTypeDto>> GetFacilityTypesAsync(CancellationToken ct = default)
    {
        return await _db.FacilityTypes
            .AsNoTracking()
            .OrderBy(ft => ft.Id)
            .Select(ft => new FacilityTypeDto(ft.Id, ft.Code, ft.NameAr, ft.NameEn))
            .ToListAsync(ct);
    }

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

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            baseQuery = baseQuery.Where(f =>
                f.NameAr.Contains(term) ||
                (f.NameEn != null && f.NameEn.Contains(term)) ||
                f.DescriptionAr.Contains(term) ||
                f.CityArea.Contains(term) ||
                f.Governorate.NameAr.Contains(term));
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
        var items = await baseQuery
            .OrderBy(f => f.Id)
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
                f.TrainingOpportunities.Count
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
                t.IsDemoData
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
            trainingDtos
        );
    }

    public async Task<PagedResultDto<EquipmentSummaryDto>> GetEquipmentAsync(EquipmentQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.Equipment
            .AsNoTracking()
            .Where(e => e.Facility.IsActive && e.Facility.ApprovalStatus == "Approved");

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            baseQuery = baseQuery.Where(e =>
                e.NameAr.Contains(term) ||
                (e.NameEn != null && e.NameEn.Contains(term)) ||
                e.DescriptionAr.Contains(term) ||
                e.Specialty.NameAr.Contains(term) ||
                e.Category.NameAr.Contains(term) ||
                e.Facility.NameAr.Contains(term) ||
                e.Facility.Governorate.NameAr.Contains(term) ||
                e.Facility.CityArea.Contains(term));
        }

        if (query.GovernorateId.HasValue) baseQuery = baseQuery.Where(e => e.Facility.GovernorateId == query.GovernorateId.Value);
        if (query.SpecialtyId.HasValue) baseQuery = baseQuery.Where(e => e.SpecialtyId == query.SpecialtyId.Value);
        if (query.CategoryId.HasValue) baseQuery = baseQuery.Where(e => e.CategoryId == query.CategoryId.Value);
        if (query.FacilityTypeId.HasValue) baseQuery = baseQuery.Where(e => e.Facility.FacilityTypeId == query.FacilityTypeId.Value);
        if (query.AvailableOnly == true) baseQuery = baseQuery.Where(e => e.IsAvailable);
        if (query.SupervisedOnly == true) baseQuery = baseQuery.Where(e => e.IsSupervised);

        baseQuery = query.Sort switch
        {
            "newest" => baseQuery.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id),
            "name" => baseQuery.OrderBy(e => e.NameAr),
            _ => baseQuery.OrderBy(e => e.Id)
        };

        var totalCount = await baseQuery.CountAsync(ct);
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
            eq.IsDemoData
        );
    }

    public async Task<PagedResultDto<TrainingSummaryDto>> GetTrainingsAsync(TrainingQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;

        var baseQuery = _db.TrainingOpportunities
            .AsNoTracking()
            .Where(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved");

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            baseQuery = baseQuery.Where(t =>
                t.TitleAr.Contains(term) ||
                (t.TitleEn != null && t.TitleEn.Contains(term)) ||
                t.DescriptionAr.Contains(term) ||
                t.Specialty.NameAr.Contains(term) ||
                t.Facility.NameAr.Contains(term) ||
                t.Facility.Governorate.NameAr.Contains(term) ||
                t.Facility.CityArea.Contains(term));
        }

        if (query.GovernorateId.HasValue) baseQuery = baseQuery.Where(t => t.Facility.GovernorateId == query.GovernorateId.Value);
        if (query.SpecialtyId.HasValue) baseQuery = baseQuery.Where(t => t.SpecialtyId == query.SpecialtyId.Value);
        if (query.FacilityTypeId.HasValue) baseQuery = baseQuery.Where(t => t.Facility.FacilityTypeId == query.FacilityTypeId.Value);
        if (query.AvailableOnly == true) baseQuery = baseQuery.Where(t => t.IsAvailable);
        if (query.SupervisedOnly == true) baseQuery = baseQuery.Where(t => t.IsSupervised);

        baseQuery = query.Sort switch
        {
            "newest" => baseQuery.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id),
            "name" => baseQuery.OrderBy(t => t.TitleAr),
            _ => baseQuery.OrderBy(t => t.Id)
        };

        var totalCount = await baseQuery.CountAsync(ct);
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
            tr.IsDemoData
        );
    }

    public async Task<PagedResultDto<SearchResultItemDto>> SearchAsync(UnifiedSearchQueryParams query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = query.PageSize;
        var type = (query.Type ?? "all").ToLowerInvariant();
        var term = string.IsNullOrWhiteSpace(query.Q) ? null : query.Q.Trim();
        var includeTraining = type is "all" or "training" && !query.CategoryId.HasValue;
        var includeEquipment = type is "all" or "equipment";

        IQueryable<TrainingOpportunity>? tq = null;
        IQueryable<Equipment>? eq = null;

        if (includeTraining)
        {
            tq = _db.TrainingOpportunities
                .AsNoTracking()
                .Where(t => t.Facility.IsActive && t.Facility.ApprovalStatus == "Approved");

            if (term is not null)
            {
                tq = tq.Where(t =>
                    t.TitleAr.Contains(term) ||
                    (t.TitleEn != null && t.TitleEn.Contains(term)) ||
                    t.DescriptionAr.Contains(term) ||
                    t.Specialty.NameAr.Contains(term) ||
                    t.Facility.NameAr.Contains(term) ||
                    t.Facility.Governorate.NameAr.Contains(term) ||
                    t.Facility.CityArea.Contains(term));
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

            if (term is not null)
            {
                eq = eq.Where(e =>
                    e.NameAr.Contains(term) ||
                    (e.NameEn != null && e.NameEn.Contains(term)) ||
                    e.DescriptionAr.Contains(term) ||
                    e.Specialty.NameAr.Contains(term) ||
                    e.Category.NameAr.Contains(term) ||
                    e.Facility.NameAr.Contains(term) ||
                    e.Facility.Governorate.NameAr.Contains(term) ||
                    e.Facility.CityArea.Contains(term));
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
            return CreatePagedResult(Array.Empty<SearchResultItemDto>(), 0, page, pageSize);
        }

        if (query.Sort == "name")
        {
            var allResults = new List<SearchResultItemDto>(totalCount);
            if (tq is not null && trainingCount > 0)
            {
                allResults.AddRange(await ProjectTrainingSearch(tq).ToListAsync(ct));
            }
            if (eq is not null && equipmentCount > 0)
            {
                allResults.AddRange(await ProjectEquipmentSearch(eq).ToListAsync(ct));
            }
            var pagedByName = allResults
                .OrderBy(x => x.TitleAr, StringComparer.CurrentCulture)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            return CreatePagedResult(pagedByName, totalCount, page, pageSize);
        }

        var skip = (page - 1) * pageSize;
        var results = new List<SearchResultItemDto>(pageSize);

        if (query.Sort == "equipment-first")
        {
            if (eq is not null && skip < equipmentCount)
            {
                var eqItems = await ProjectEquipmentSearch(eq.OrderBy(e => e.Id))
                    .Skip(skip)
                    .Take(pageSize)
                    .ToListAsync(ct);
                results.AddRange(eqItems);
            }

            var remaining = pageSize - results.Count;
            if (remaining > 0 && tq is not null && trainingCount > 0)
            {
                var trSkip = Math.Max(0, skip - equipmentCount);
                var trItems = await ProjectTrainingSearch(tq.OrderBy(t => t.Id))
                    .Skip(trSkip)
                    .Take(remaining)
                    .ToListAsync(ct);
                results.AddRange(trItems);
            }
        }
        else
        {
            if (tq is not null && skip < trainingCount)
            {
                var trItems = await ProjectTrainingSearch(tq.OrderBy(t => t.Id))
                    .Skip(skip)
                    .Take(pageSize)
                    .ToListAsync(ct);
                results.AddRange(trItems);
            }

            var remaining = pageSize - results.Count;
            if (remaining > 0 && eq is not null && equipmentCount > 0)
            {
                var eqSkip = Math.Max(0, skip - trainingCount);
                var eqItems = await ProjectEquipmentSearch(eq.OrderBy(e => e.Id))
                    .Skip(eqSkip)
                    .Take(remaining)
                    .ToListAsync(ct);
                results.AddRange(eqItems);
            }
        }

        return CreatePagedResult(results, totalCount, page, pageSize);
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
            t.IsDemoData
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
            e.IsDemoData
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

    private static PagedResultDto<T> CreatePagedResult<T>(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResultDto<T>(items, totalCount, page, pageSize, totalPages);
    }
}
