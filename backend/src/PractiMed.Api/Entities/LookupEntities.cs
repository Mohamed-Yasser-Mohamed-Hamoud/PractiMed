namespace PractiMed.Api.Entities;

public class Governorate
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public ICollection<Facility> Facilities { get; set; } = new List<Facility>();
}

public class Specialty
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string IconName { get; set; } = "science";
    public int SortOrder { get; set; }

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    public ICollection<TrainingOpportunity> TrainingOpportunities { get; set; } = new List<TrainingOpportunity>();
}

public class EquipmentCategory
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}

public class FacilityType
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;

    public ICollection<Facility> Facilities { get; set; } = new List<Facility>();
}
