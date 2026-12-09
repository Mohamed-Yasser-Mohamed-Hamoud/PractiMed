using PractiMed.Api.Data;
using PractiMed.Api.Entities;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Services;

/// <summary>
/// The single place a facility's plan is written. The admin's manual plan change and an approved
/// wallet payment both call this, so paying for Gold activates exactly what the manual path activates,
/// with the same history row and the same audit wording. Nothing else may set the plan columns.
/// </summary>
public static class PlanActivation
{
    public static PlanChangeLog Apply(
        PractiMedDbContext db,
        Facility facility,
        string plan,
        DateTime? startsAt,
        DateTime? expiresAt,
        string? note,
        int? actorUserId,
        string? actorEmail,
        DateTime now)
    {
        var fromPlan = facility.Plan;
        facility.Plan = plan;
        if (plan == PlanPolicy.Gold)
        {
            facility.PlanStartedAt = startsAt;
        }
        facility.PlanExpiresAt = expiresAt;
        facility.PlanNote = string.IsNullOrWhiteSpace(note) ? facility.PlanNote : note.Trim();

        var log = new PlanChangeLog
        {
            FacilityId = facility.Id,
            FromPlan = fromPlan,
            ToPlan = plan,
            StartsAt = startsAt,
            ExpiresAt = expiresAt,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ChangedByUserId = actorUserId,
            ChangedByEmail = actorEmail,
            CreatedAt = now
        };

        db.PlanChangeLogs.Add(log);
        return log;
    }
}
