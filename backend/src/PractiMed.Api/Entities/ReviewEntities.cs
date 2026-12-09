namespace PractiMed.Api.Entities;

/// <summary>
/// A student's academic details: one row per account that holds the Student role. Kept beside
/// <see cref="User"/> instead of on it, so provider accounts carry no student columns and this
/// change adds tables without altering the ones already deployed.
/// </summary>
public class StudentProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string University { get; set; } = string.Empty;

    /// <summary>Year of study, 1 to 7, so a seven-year medical programme fits.</summary>
    public int AcademicYear { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}

/// <summary>
/// A comment left on a profile: a student's profile or a facility's profile. Any signed-in account
/// may leave one, and may leave more than one. Only its author can edit or delete it.
/// </summary>
public class Review
{
    public const string TargetStudent = "Student";
    public const string TargetFacility = "Facility";

    public int Id { get; set; }

    /// <summary><see cref="TargetStudent"/> or <see cref="TargetFacility"/>.</summary>
    public string TargetType { get; set; } = string.Empty;

    /// <summary>Set when <see cref="TargetType"/> is Student.</summary>
    public int? StudentUserId { get; set; }

    /// <summary>Set when <see cref="TargetType"/> is Facility.</summary>
    public int? FacilityId { get; set; }

    public int AuthorUserId { get; set; }

    /// <summary>1 to 5 when the author scored the profile; null for a comment left without a score.</summary>
    public int? Rating { get; set; }

    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public User? Student { get; set; }
    public Facility? Facility { get; set; }
    public User Author { get; set; } = null!;
}
