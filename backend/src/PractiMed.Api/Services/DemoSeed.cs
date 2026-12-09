using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services;

/// <summary>
/// Development-only demo data for screenshots and manual walks: one Gold facility with a live plan,
/// a promoted training, a published article and a month of metrics.
///
/// This is not the production seed. It runs only when the host is Development and DemoSeed=true, it
/// never touches a facility that already carries demo data from a previous run, and it writes nothing
/// a real deployment would ship.
/// </summary>
public static class DemoSeed
{
    private const string Marker = "demo-seed";

    public static async Task ApplyAsync(PractiMedDbContext db, IConfiguration config, ILogger log, CancellationToken ct = default)
    {
        if (!config.GetValue<bool>("DemoSeed"))
        {
            return;
        }

        if (await db.Facilities.AnyAsync(f => f.PlanNote == Marker, ct))
        {
            return;
        }

        var facility = await db.Facilities
            .Where(f => f.ApprovalStatus == "Approved")
            .OrderBy(f => f.Id)
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            log.LogWarning("DemoSeed skipped: no approved facility to upgrade.");
            return;
        }

        var now = DateTime.UtcNow;
        facility.Plan = "Gold";
        facility.PlanStartedAt = now.AddDays(-10);
        facility.PlanExpiresAt = now.AddDays(14);
        facility.PlanNote = Marker;
        facility.HighlightsAr =
            "معمل معتمد للتحاليل الطبية المتخصصة.\n" +
            "خدمات إضافية لمشتركي Gold: أولوية في المواعيد، تقرير شهري مبسط، واستشارة تحليل مجانية.\n" +
            "فريق من ١٢ فنيًا وأخصائيًا، وأجهزة حديثة للتحاليل المناعية والجزيئية.";

        // The seeded placeholder SVG reads as an empty grey block on a profile; a demo listing that
        // goes into screenshots should look like a live one.
        var cover = await db.FacilityImages
            .Where(i => i.FacilityId == facility.Id)
            .OrderByDescending(i => i.IsCover)
            .ThenBy(i => i.SortOrder)
            .FirstOrDefaultAsync(ct);

        if (cover is null)
        {
            db.FacilityImages.Add(new FacilityImage
            {
                FacilityId = facility.Id,
                ImageUrl = "/images/hero_lab_training.jpg",
                AltText = "قاعة التدريب العملي بالمعمل",
                IsCover = true,
                SortOrder = 1
            });
        }
        else if (cover.ImageUrl.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            cover.ImageUrl = "/images/hero_lab_training.jpg";
            cover.IsCover = true;
        }

        var training = await db.TrainingOpportunities
            .Where(t => t.FacilityId == facility.Id)
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync(ct);

        if (training is not null)
        {
            training.IsPromoted = true;
        }

        if (!await db.Articles.AnyAsync(a => a.FacilityId == facility.Id, ct))
        {
            db.Articles.Add(new Article
            {
                FacilityId = facility.Id,
                TitleAr = "كيف تختار التحليل المناسب قبل زيارة الطبيب؟",
                Slug = "choose-the-right-test-before-your-visit",
                SummaryAr = "دليل مختصر لاختيار التحاليل الأساسية التي يطلبها الطبيب عادةً، ومتى تحتاج تحليلًا متخصصًا.",
                BodyAr =
                    "يبدأ التشخيص الجيد بسؤال واضح: ما الذي تريد أن تعرفه عن صحتك؟\n\n" +
                    "التحاليل الأساسية مثل صورة الدم الكاملة ووظائف الكبد والكلى تعطي صورة عامة، " +
                    "بينما تحتاج الأعراض المستمرة إلى تحاليل متخصصة يحددها الطبيب.\n\n" +
                    "احضر تقاريرك السابقة، وأخبر الفني بالأدوية التي تتناولها، والتزم بالصيام إذا طلبه التحليل.",
                Status = "Published",
                CreatedAt = now.AddDays(-8),
                UpdatedAt = now.AddDays(-7),
                SubmittedAt = now.AddDays(-8),
                PublishedAt = now.AddDays(-7)
            });
        }

        var today = DateOnly.FromDateTime(now);
        var metrics = new[]
        {
            FacilityMetricType.ProfileView,
            FacilityMetricType.SearchAppearance,
            FacilityMetricType.PhoneClick,
            FacilityMetricType.WhatsAppClick,
            FacilityMetricType.TrainingView
        };

        var totals = await db.FacilityMetricTotals
            .Where(t => t.FacilityId == facility.Id)
            .ToDictionaryAsync(t => t.Metric, ct);

        for (var dayOffset = 0; dayOffset < 30; dayOffset++)
        {
            var date = today.AddDays(-dayOffset);

            foreach (var metric in metrics)
            {
                var visitors = Math.Max(1, (int)((dayOffset % 5) + (int)metric));
                for (var v = 0; v < visitors; v++)
                {
                    db.FacilityDailyMetrics.Add(new FacilityDailyMetric
                    {
                        FacilityId = facility.Id,
                        Metric = (byte)metric,
                        EventDate = date,
                        VisitorHash = $"{Marker}-{dayOffset}-{metric}-{v}"
                    });
                }

                if (!totals.TryGetValue((byte)metric, out var row))
                {
                    row = new FacilityMetricTotal
                    {
                        FacilityId = facility.Id,
                        Metric = (byte)metric,
                        Total = 0
                    };
                    db.FacilityMetricTotals.Add(row);
                    totals[(byte)metric] = row;
                }

                row.Total += visitors;
            }
        }

        await db.SaveChangesAsync(ct);
        log.LogInformation("DemoSeed: facility {FacilityId} set to Gold until {Expiry:u} with demo metrics.", facility.Id, facility.PlanExpiresAt);
    }
}
