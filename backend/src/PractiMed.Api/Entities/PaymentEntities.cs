namespace PractiMed.Api.Entities;

/// <summary>
/// One admin-editable platform setting, keyed by a stable name. The admin panel writes these, so a
/// value such as the Gold price or the wallet number changes without a deploy.
/// </summary>
public class PlatformSetting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedByEmail { get; set; }
}

/// <summary>
/// A wallet transfer a provider says it made, and the admin decision on it. The row is written by the
/// provider and only ever decided by an admin; approving it is what moves the facility to Gold.
/// </summary>
public class PaymentRequest
{
    public int Id { get; set; }

    /// <summary>
    /// What the money buys. Only a facility plan today; a student booking can reuse the same
    /// settings, queue and approval without a second payment mechanism, which is why the facility
    /// link is optional and the kind is spelled out.
    /// </summary>
    public string Kind { get; set; } = "FacilityPlan";

    public int? FacilityId { get; set; }
    public int? SubmittedByUserId { get; set; }
    public string Plan { get; set; } = "Gold";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Reference { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";

    /// <summary>The stored receipt image. Never served from a public URL; only an admin session can read it.</summary>
    public int? ReceiptImageId { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedByUserId { get; set; }
    public string? ReviewedByEmail { get; set; }
    public string? RejectionReason { get; set; }

    /// <summary>The Gold expiry this payment bought, filled in when it is approved.</summary>
    public DateTime? ActivatedUntil { get; set; }

    public Facility? Facility { get; set; }
}
