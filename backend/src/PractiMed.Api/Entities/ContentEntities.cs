namespace PractiMed.Api.Entities;

/// <summary>A Gold provider's article. Plain text, server-generated slug, admin review before publication.</summary>
public class Article
{
    public int Id { get; set; }
    public int FacilityId { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string SummaryAr { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int? ReviewedByUserId { get; set; }

    public Facility Facility { get; set; } = null!;
}

/// <summary>What a visitor did on a Gold facility's public pages.</summary>
public enum FacilityMetricType : byte
{
    ProfileView = 1,
    EquipmentView = 2,
    TrainingView = 3,
    PhoneClick = 4,
    WhatsAppClick = 5,
    SearchAppearance = 6
}

/// <summary>
/// One row per facility, metric, day and visitor hash. The unique index turns a refresh into a no-op,
/// so the same visitor counts once a day per metric and a flood cannot grow the table.
/// </summary>
public class FacilityDailyMetric
{
    public long Id { get; set; }
    public int FacilityId { get; set; }
    public byte Metric { get; set; }
    public DateOnly EventDate { get; set; }
    public string VisitorHash { get; set; } = string.Empty;

    public Facility Facility { get; set; } = null!;
}

/// <summary>Lifetime counters, kept beside the daily rows so pruning old days never loses the totals.</summary>
public class FacilityMetricTotal
{
    public int FacilityId { get; set; }
    public byte Metric { get; set; }
    public long Total { get; set; }
}
