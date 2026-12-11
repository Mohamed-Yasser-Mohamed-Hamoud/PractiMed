namespace PractiMed.Api.Entities;

public class Equipment
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string DescriptionAr { get; set; } = string.Empty;
    public int FacilityId { get; set; }
    public int CategoryId { get; set; }
    public int SpecialtyId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public string AvailabilityLabelAr { get; set; } = "متاح للتدريب بإشراف";
    public bool IsSupervised { get; set; } = true;
    public string SupervisionInfoAr { get; set; } = string.Empty;
    public string UsageRequirementsAr { get; set; } = string.Empty;
    public string? CapabilitiesText { get; set; }
    public string? ApplicationsText { get; set; }
    public bool IsDemoData { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Facility Facility { get; set; } = null!;
    public EquipmentCategory Category { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
    public ICollection<EquipmentImage> Images { get; set; } = new List<EquipmentImage>();
}

public class EquipmentImage
{
    public int Id { get; set; }
    public int EquipmentId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }

    public Equipment Equipment { get; set; } = null!;
}

public class TrainingOpportunity
{
    public int Id { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string? TitleEn { get; set; }
    public string DescriptionAr { get; set; } = string.Empty;
    public int FacilityId { get; set; }
    public int SpecialtyId { get; set; }
    public string? EquipmentCoveredAr { get; set; }
    public string? LearningObjectivesText { get; set; }
    public string SupervisionDetailsAr { get; set; } = string.Empty;
    public string RequirementsAr { get; set; } = string.Empty;
    public string? DurationAr { get; set; }
    public string? ScheduleAr { get; set; }
    public string? AttendanceModeAr { get; set; }
    public string? CertificateInfoAr { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsSupervised { get; set; } = true;

    /// <summary>
    /// The course price in Egyptian pounds. Null on courses written before the field existed, which the
    /// pages say out loud rather than showing a zero that looks like a free course.
    /// </summary>
    public decimal? PriceEgp { get; set; }

    public bool IsDemoData { get; set; } = true;

    /// <summary>Gold-only promotion flag. Ignored while the facility's plan is not active.</summary>
    public bool IsPromoted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Facility Facility { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
    public ICollection<TrainingImage> Images { get; set; } = new List<TrainingImage>();
}

public class TrainingImage
{
    public int Id { get; set; }
    public int TrainingOpportunityId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }

    public TrainingOpportunity TrainingOpportunity { get; set; } = null!;
}

public class Report
{
    public int Id { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public int TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? ReporterEmail { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
