namespace PractiMed.Api.Entities;

public class Facility
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string DescriptionAr { get; set; } = string.Empty;
    public string? DescriptionEn { get; set; }
    public int FacilityTypeId { get; set; }
    public int GovernorateId { get; set; }
    public string CityArea { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? WorkingHours { get; set; }
    public string? SupervisionPolicyAr { get; set; }
    public string ApprovalStatus { get; set; } = "Approved";
    public bool IsActive { get; set; } = true;
    public bool IsDemoData { get; set; } = true;
    public int? OwnerUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Plan state. Server-owned: only the admin plan endpoint writes these, and no provider request
    // model carries them. Expiry is read at query time through PlanPolicy, so nothing runs on a timer.
    public string Plan { get; set; } = "Free";
    public DateTime? PlanStartedAt { get; set; }
    public DateTime? PlanExpiresAt { get; set; }
    public string? PlanNote { get; set; }

    /// <summary>Extra premium section shown on a Gold profile ("what we offer").</summary>
    public string? HighlightsAr { get; set; }

    public FacilityType FacilityType { get; set; } = null!;
    public Governorate Governorate { get; set; } = null!;
    public User? OwnerUser { get; set; }
    public FacilityContact? Contact { get; set; }
    public ICollection<FacilityImage> Images { get; set; } = new List<FacilityImage>();
    public ICollection<FacilitySpecialty> Specialties { get; set; } = new List<FacilitySpecialty>();
    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    public ICollection<TrainingOpportunity> TrainingOpportunities { get; set; } = new List<TrainingOpportunity>();
    public ICollection<Article> Articles { get; set; } = new List<Article>();
}

public class FacilityContact
{
    public int Id { get; set; }
    public int FacilityId { get; set; }
    public string? PhoneNumber { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }

    public Facility Facility { get; set; } = null!;
}

public class FacilityImage
{
    public int Id { get; set; }
    public int FacilityId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public bool IsCover { get; set; }
    public int SortOrder { get; set; }

    public Facility Facility { get; set; } = null!;
}

/// <summary>The specialties a facility declares it works in, chosen by its owner.</summary>
public class FacilitySpecialty
{
    public int FacilityId { get; set; }
    public int SpecialtyId { get; set; }

    public Facility Facility { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
}
