namespace PractiMed.Api.Entities;

/// <summary>What an admin did, to what, and when. Written on every admin mutation.</summary>
public class AdminAuditLog
{
    public long Id { get; set; }
    public int? ActorUserId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? TargetType { get; set; }
    public int? TargetId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>One granted permission for one admin account. Super Admins hold every permission implicitly.</summary>
public class AdminPermission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Permission { get; set; } = string.Empty;

    public User User { get; set; } = null!;
}

/// <summary>Who moved a facility between plans, when, and until when. Also the provider's subscription history.</summary>
public class PlanChangeLog
{
    public long Id { get; set; }
    public int FacilityId { get; set; }
    public string FromPlan { get; set; } = string.Empty;
    public string ToPlan { get; set; } = string.Empty;
    public DateTime? StartsAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? Note { get; set; }
    public int? ChangedByUserId { get; set; }
    public string? ChangedByEmail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Facility Facility { get; set; } = null!;
}
