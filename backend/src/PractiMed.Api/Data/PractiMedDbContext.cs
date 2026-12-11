using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Data;

public class PractiMedDbContext : DbContext
{
    public PractiMedDbContext(DbContextOptions<PractiMedDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Governorate> Governorates => Set<Governorate>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<EquipmentCategory> EquipmentCategories => Set<EquipmentCategory>();
    public DbSet<FacilityType> FacilityTypes => Set<FacilityType>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<FacilityContact> FacilityContacts => Set<FacilityContact>();
    public DbSet<FacilitySpecialty> FacilitySpecialties => Set<FacilitySpecialty>();
    public DbSet<StoredImage> StoredImages => Set<StoredImage>();
    public DbSet<FacilityImage> FacilityImages => Set<FacilityImage>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<EquipmentImage> EquipmentImages => Set<EquipmentImage>();
    public DbSet<TrainingOpportunity> TrainingOpportunities => Set<TrainingOpportunity>();
    public DbSet<TrainingImage> TrainingImages => Set<TrainingImage>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<AdminPermission> AdminPermissions => Set<AdminPermission>();
    public DbSet<PlanChangeLog> PlanChangeLogs => Set<PlanChangeLog>();
    public DbSet<FacilityDailyMetric> FacilityDailyMetrics => Set<FacilityDailyMetric>();
    public DbSet<FacilityMetricTotal> FacilityMetricTotals => Set<FacilityMetricTotal>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();
    public DbSet<PaymentRequest> PaymentRequests => Set<PaymentRequest>();
    public DbSet<UserRoleGrant> UserRoleGrants => Set<UserRoleGrant>();
    public DbSet<AccountConfirmation> AccountConfirmations => Set<AccountConfirmation>();
    public DbSet<EmailCodeRequest> EmailCodeRequests => Set<EmailCodeRequest>();
    public DbSet<LoginThrottle> LoginThrottles => Set<LoginThrottle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).HasMaxLength(200);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<UserRoleGrant>(e =>
        {
            e.ToTable("UserRoleGrants");
            e.HasKey(x => x.Id);
            e.Property(x => x.GrantedAt).IsRequired();
            e.HasOne(x => x.User).WithMany(u => u.RoleGrants).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            // One active grant per role per account; a revoked row stays as history.
            e.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique().HasFilter("[RevokedAt] IS NULL");
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.Id);
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.Property(x => x.SecurityStamp).HasMaxLength(64);
            e.Property(x => x.PhoneNumber).HasMaxLength(30);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Governorate>(e =>
        {
            e.ToTable("Governorates");
            e.HasKey(x => x.Id);
            e.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.NameAr).IsUnique();
            e.HasIndex(x => x.SortOrder);
        });

        modelBuilder.Entity<Specialty>(e =>
        {
            e.ToTable("Specialties");
            e.HasKey(x => x.Id);
            e.Property(x => x.NameAr).HasMaxLength(120).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.Property(x => x.IconName).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.NameAr).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<EquipmentCategory>(e =>
        {
            e.ToTable("EquipmentCategories");
            e.HasKey(x => x.Id);
            e.Property(x => x.NameAr).HasMaxLength(120).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.NameAr).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<FacilityType>(e =>
        {
            e.ToTable("FacilityTypes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<Facility>(e =>
        {
            e.ToTable("Facilities");
            e.HasKey(x => x.Id);
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.DescriptionAr).HasMaxLength(2000).IsRequired();
            e.Property(x => x.DescriptionEn).HasMaxLength(2000);
            e.Property(x => x.CityArea).HasMaxLength(120).IsRequired();
            e.Property(x => x.Address).HasMaxLength(300).IsRequired();
            e.Property(x => x.WorkingHours).HasMaxLength(200);
            e.Property(x => x.SupervisionPolicyAr).HasMaxLength(1000);
            e.Property(x => x.ApprovalStatus).HasMaxLength(30).IsRequired();
            e.Property(x => x.Plan).HasMaxLength(16).IsRequired().HasDefaultValue("Free");
            e.Property(x => x.PlanNote).HasMaxLength(300);
            e.Property(x => x.HighlightsAr).HasMaxLength(1000);
            e.HasIndex(x => new { x.IsActive, x.ApprovalStatus });
            e.HasIndex(x => new { x.Plan, x.PlanExpiresAt });
            e.HasIndex(x => x.GovernorateId);
            e.HasIndex(x => x.FacilityTypeId);

            e.HasOne(x => x.FacilityType)
                .WithMany(ft => ft.Facilities)
                .HasForeignKey(x => x.FacilityTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Governorate)
                .WithMany(g => g.Facilities)
                .HasForeignKey(x => x.GovernorateId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.OwnerUser)
                .WithMany(u => u.OwnedFacilities)
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<FacilityContact>(e =>
        {
            e.ToTable("FacilityContacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.PhoneNumber).HasMaxLength(30);
            e.Property(x => x.WhatsAppNumber).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Website).HasMaxLength(300);
            e.HasIndex(x => x.FacilityId).IsUnique();
            e.HasOne(x => x.Facility)
                .WithOne(f => f.Contact)
                .HasForeignKey<FacilityContact>(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FacilityImage>(e =>
        {
            e.ToTable("FacilityImages");
            e.HasKey(x => x.Id);
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.AltText).HasMaxLength(250);
            e.HasOne(x => x.Facility)
                .WithMany(f => f.Images)
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlatformSetting>(e =>
        {
            e.ToTable("PlatformSettings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(64);
            e.Property(x => x.Value).HasMaxLength(400).IsRequired();
            e.Property(x => x.UpdatedByEmail).HasMaxLength(200);
        });

        modelBuilder.Entity<PaymentRequest>(e =>
        {
            e.ToTable("PaymentRequests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Kind).HasMaxLength(30).IsRequired();
            e.Property(x => x.Plan).HasMaxLength(20).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(8).IsRequired();
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ReviewedByEmail).HasMaxLength(200);
            e.Property(x => x.RejectionReason).HasMaxLength(500);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.Status, x.SubmittedAt });
            e.HasIndex(x => x.FacilityId);
            e.HasOne(x => x.Facility)
                .WithMany()
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StoredImage>(e =>
        {
            e.ToTable("StoredImages");
            e.Property(x => x.Key).HasMaxLength(64).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<FacilitySpecialty>(e =>
        {
            e.ToTable("FacilitySpecialties");
            e.HasKey(x => new { x.FacilityId, x.SpecialtyId });
            e.HasOne(x => x.Facility)
                .WithMany(f => f.Specialties)
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Specialty)
                .WithMany()
                .HasForeignKey(x => x.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Equipment>(e =>
        {
            e.ToTable("Equipment");
            e.HasKey(x => x.Id);
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.DescriptionAr).HasMaxLength(2000).IsRequired();
            e.Property(x => x.AvailabilityLabelAr).HasMaxLength(120).IsRequired();
            e.Property(x => x.SupervisionInfoAr).HasMaxLength(1000).IsRequired();
            e.Property(x => x.UsageRequirementsAr).HasMaxLength(1000).IsRequired();
            e.Property(x => x.CapabilitiesText).HasMaxLength(2000);
            e.Property(x => x.ApplicationsText).HasMaxLength(2000);
            e.HasIndex(x => x.FacilityId);
            e.HasIndex(x => x.CategoryId);
            e.HasIndex(x => x.SpecialtyId);
            e.HasIndex(x => new { x.IsAvailable, x.IsSupervised });

            e.HasOne(x => x.Facility)
                .WithMany(f => f.Equipment)
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Category)
                .WithMany(c => c.Equipment)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Specialty)
                .WithMany(s => s.Equipment)
                .HasForeignKey(x => x.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EquipmentImage>(e =>
        {
            e.ToTable("EquipmentImages");
            e.HasKey(x => x.Id);
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.AltText).HasMaxLength(250);
            e.HasOne(x => x.Equipment)
                .WithMany(eq => eq.Images)
                .HasForeignKey(x => x.EquipmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TrainingOpportunity>(e =>
        {
            e.ToTable("TrainingOpportunities");
            e.HasKey(x => x.Id);
            e.Property(x => x.TitleAr).HasMaxLength(220).IsRequired();
            e.Property(x => x.TitleEn).HasMaxLength(220);
            e.Property(x => x.DescriptionAr).HasMaxLength(2000).IsRequired();
            e.Property(x => x.EquipmentCoveredAr).HasMaxLength(1000);
            e.Property(x => x.LearningObjectivesText).HasMaxLength(2500);
            e.Property(x => x.SupervisionDetailsAr).HasMaxLength(1000).IsRequired();
            e.Property(x => x.RequirementsAr).HasMaxLength(1000).IsRequired();
            e.Property(x => x.DurationAr).HasMaxLength(150);
            e.Property(x => x.ScheduleAr).HasMaxLength(300);
            e.Property(x => x.AttendanceModeAr).HasMaxLength(100);
            e.Property(x => x.CertificateInfoAr).HasMaxLength(500);
            e.Property(x => x.IsPromoted).HasDefaultValue(false);
            e.Property(x => x.PriceEgp).HasPrecision(10, 2);
            e.HasIndex(x => x.FacilityId);
            e.HasIndex(x => x.SpecialtyId);
            e.HasIndex(x => new { x.IsAvailable, x.IsSupervised });

            e.HasOne(x => x.Facility)
                .WithMany(f => f.TrainingOpportunities)
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Specialty)
                .WithMany(s => s.TrainingOpportunities)
                .HasForeignKey(x => x.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TrainingImage>(e =>
        {
            e.ToTable("TrainingImages");
            e.HasKey(x => x.Id);
            e.Property(x => x.ImageUrl).HasMaxLength(500).IsRequired();
            e.Property(x => x.AltText).HasMaxLength(250);
            e.HasOne(x => x.TrainingOpportunity)
                .WithMany(t => t.Images)
                .HasForeignKey(x => x.TrainingOpportunityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Report>(e =>
        {
            e.ToTable("Reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetType).HasMaxLength(40).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.ReporterEmail).HasMaxLength(200);
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Article>(e =>
        {
            e.ToTable("Articles");
            e.HasKey(x => x.Id);
            e.Property(x => x.TitleAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(220).IsRequired();
            e.Property(x => x.SummaryAr).HasMaxLength(400).IsRequired();
            e.Property(x => x.BodyAr).HasMaxLength(20000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.RejectionReason).HasMaxLength(400);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.FacilityId, x.Status });
            e.HasIndex(x => new { x.Status, x.PublishedAt });
            e.HasOne(x => x.Facility)
                .WithMany(f => f.Articles)
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlanChangeLog>(e =>
        {
            e.ToTable("PlanChangeLogs");
            e.HasKey(x => x.Id);
            e.Property(x => x.FromPlan).HasMaxLength(16).IsRequired();
            e.Property(x => x.ToPlan).HasMaxLength(16).IsRequired();
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.ChangedByEmail).HasMaxLength(200);
            e.HasIndex(x => new { x.FacilityId, x.CreatedAt });
            e.HasOne(x => x.Facility)
                .WithMany()
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FacilityDailyMetric>(e =>
        {
            e.ToTable("FacilityDailyMetrics");
            e.HasKey(x => x.Id);
            e.Property(x => x.VisitorHash).HasMaxLength(16).IsRequired();
            // One visitor counts once a day per metric: a refresh, or a flood, cannot add a second row.
            e.HasIndex(x => new { x.FacilityId, x.Metric, x.EventDate, x.VisitorHash }).IsUnique();
            e.HasIndex(x => new { x.FacilityId, x.EventDate });
            e.HasOne(x => x.Facility)
                .WithMany()
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FacilityMetricTotal>(e =>
        {
            e.ToTable("FacilityMetricTotals");
            e.HasKey(x => new { x.FacilityId, x.Metric });
        });

        modelBuilder.Entity<AdminPermission>(e =>
        {
            e.ToTable("AdminPermissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Permission).HasMaxLength(60).IsRequired();
            e.HasIndex(x => new { x.UserId, x.Permission }).IsUnique();
            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminAuditLog>(e =>
        {
            e.ToTable("AdminAuditLogs");
            e.HasKey(x => x.Id);
            e.Property(x => x.ActorEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.ActorRole).HasMaxLength(50).IsRequired();
            e.Property(x => x.Action).HasMaxLength(60).IsRequired();
            e.Property(x => x.TargetType).HasMaxLength(40);
            e.Property(x => x.Details).HasMaxLength(500);
            e.Property(x => x.IpAddress).HasMaxLength(45);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.Action);
        });
        modelBuilder.Entity<StudentProfile>(e =>
        {
            e.ToTable("StudentProfiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.University).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User)
                .WithOne()
                .HasForeignKey<StudentProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Codes that are not about opening an account: a new password, or proving the mailbox
        // before the account is deleted. One row per account and purpose.
        modelBuilder.Entity<EmailCodeRequest>(e =>
        {
            e.ToTable("EmailCodeRequests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Purpose).HasMaxLength(40).IsRequired();
            e.Property(x => x.CodeHash).HasMaxLength(128).IsRequired();
            e.HasIndex(x => new { x.UserId, x.Purpose }).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // Wrong-password counting per account, so one attacker cannot lock out a whole carrier.
        modelBuilder.Entity<LoginThrottle>(e =>
        {
            e.ToTable("LoginThrottles");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // One row per account: it carries the emailed code until the address is proved, then the
        // moment it was proved and who proved it. The account cannot sign in while ConfirmedAt is null.
        modelBuilder.Entity<AccountConfirmation>(e =>
        {
            e.ToTable("AccountConfirmations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Note).HasMaxLength(200);
            e.Property(x => x.CodeHash).HasMaxLength(128);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // One table for both kinds of comment. Exactly one of StudentUserId / FacilityId is set,
        // which the controller enforces when it resolves the target.
        modelBuilder.Entity<Review>(e =>
        {
            e.ToTable("Reviews");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000).IsRequired();
            e.HasIndex(x => new { x.TargetType, x.StudentUserId });
            e.HasIndex(x => new { x.TargetType, x.FacilityId });
            e.HasIndex(x => x.AuthorUserId);

            e.HasOne(x => x.Author)
                .WithMany()
                .HasForeignKey(x => x.AuthorUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Facility)
                .WithMany()
                .HasForeignKey(x => x.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
