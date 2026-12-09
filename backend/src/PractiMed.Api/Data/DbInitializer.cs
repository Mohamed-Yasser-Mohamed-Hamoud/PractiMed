using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Data;

public static class DbInitializer
{
    /// <summary>
    /// Seeds the reference data and the demo rows. Every set has its own existence check, so a run
    /// that stopped half way is completed by the next one and a fully seeded database is left alone.
    /// The whole seed is one transaction on a relational store, so a failure part way through rolls
    /// back instead of leaving a state that the guards would later skip.
    /// </summary>
    public static async Task SeedAsync(PractiMedDbContext context, CancellationToken ct = default)
    {
        if (!context.Database.IsRelational())
        {
            // The in-memory provider has no transactions; the per-set guards still make this idempotent.
            await SeedAllAsync(context, ct);
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        await SeedAllAsync(context, ct);
        await transaction.CommitAsync(ct);
    }

    private static async Task SeedAllAsync(PractiMedDbContext context, CancellationToken ct = default)
    {
        // 1. Seed Roles
        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { Name = "Student", Description = "طالب أو باحث في التخصصات الطبية والصحية" },
                new Role { Name = "Provider", Description = "مقدم خدمة (معمل تحاليل طبية خاص أو مستشفى خاص)" },
                new Role { Name = "Admin", Description = "مدير منصة PractiMed" },
                new Role { Name = "SuperAdmin", Description = "المدير الأعلى للمنصة (مالك الموقع)" }
            );
            await context.SaveChangesAsync();
        }

        // 2. Seed FacilityTypes (Private labs and private hospitals only)
        if (!await context.FacilityTypes.AnyAsync())
        {
            context.FacilityTypes.AddRange(
                new FacilityType { Code = "PrivateLab", NameAr = "معمل تحاليل طبية خاص", NameEn = "Private Medical Laboratory" },
                new FacilityType { Code = "PrivateHospital", NameAr = "مستشفى خاص", NameEn = "Private Hospital" }
            );
            await context.SaveChangesAsync();
        }

        // 3. Seed all 27 Egyptian Governorates
        if (!await context.Governorates.AnyAsync())
        {
            var governorates = new (string Ar, string En, int Order)[]
            {
                ("القاهرة", "Cairo", 1),
                ("الجيزة", "Giza", 2),
                ("الإسكندرية", "Alexandria", 3),
                ("القليوبية", "Qalyubia", 4),
                ("الشرقية", "Sharqia", 5),
                ("الدقهلية", "Dakahlia", 6),
                ("الغربية", "Gharbia", 7),
                ("المنوفية", "Monufia", 8),
                ("البحيرة", "Beheira", 9),
                ("كفر الشيخ", "Kafr El Sheikh", 10),
                ("دمياط", "Damietta", 11),
                ("بورسعيد", "Port Said", 12),
                ("الإسماعيلية", "Ismailia", 13),
                ("السويس", "Suez", 14),
                ("شمال سيناء", "North Sinai", 15),
                ("جنوب سيناء", "South Sinai", 16),
                ("البحر الأحمر", "Red Sea", 17),
                ("مطروح", "Matrouh", 18),
                ("الوادي الجديد", "New Valley", 19),
                ("الفيوم", "Fayoum", 20),
                ("بني سويف", "Beni Suef", 21),
                ("المنيا", "Minya", 22),
                ("أسيوط", "Assiut", 23),
                ("سوهاج", "Sohag", 24),
                ("قنا", "Qena", 25),
                ("الأقصر", "Luxor", 26),
                ("أسوان", "Aswan", 27)
            };

            context.Governorates.AddRange(governorates.Select(g => new Governorate
            {
                NameAr = g.Ar,
                NameEn = g.En,
                SortOrder = g.Order
            }));
            await context.SaveChangesAsync();
        }

        // 4. Seed Specialties
        if (!await context.Specialties.AnyAsync())
        {
            context.Specialties.AddRange(
                new Specialty { NameAr = "المختبرات الطبية", NameEn = "Medical Laboratories", Slug = "medical-laboratories", IconName = "science", SortOrder = 1 },
                new Specialty { NameAr = "التكنولوجيا الحيوية", NameEn = "Biotechnology", Slug = "biotechnology", IconName = "biotech", SortOrder = 2 },
                new Specialty { NameAr = "الميكروبيولوجي", NameEn = "Microbiology", Slug = "microbiology", IconName = "coronavirus", SortOrder = 3 },
                new Specialty { NameAr = "أمراض الدم", NameEn = "Hematology", Slug = "hematology", IconName = "hematology", SortOrder = 4 },
                new Specialty { NameAr = "البيولوجيا الجزيئية", NameEn = "Molecular Biology", Slug = "molecular-biology", IconName = "genetics", SortOrder = 5 },
                new Specialty { NameAr = "الكيمياء الإكلينيكية", NameEn = "Clinical Chemistry", Slug = "clinical-chemistry", IconName = "experiment", SortOrder = 6 },
                new Specialty { NameAr = "التدريب الطبي", NameEn = "Clinical Training", Slug = "clinical-training", IconName = "medical_services", SortOrder = 7 }
            );
            await context.SaveChangesAsync();
        }

        // 5. Seed Equipment Categories
        if (!await context.EquipmentCategories.AnyAsync())
        {
            context.EquipmentCategories.AddRange(
                new EquipmentCategory { NameAr = "أجهزة الكيمياء الإكلينيكية", NameEn = "Clinical Chemistry Analyzers", Slug = "chemistry-analyzers" },
                new EquipmentCategory { NameAr = "أجهزة أمراض الدم", NameEn = "Hematology Analyzers", Slug = "hematology-analyzers" },
                new EquipmentCategory { NameAr = "أجهزة البيولوجيا الجزيئية", NameEn = "Molecular Biology Devices", Slug = "molecular-devices" },
                new EquipmentCategory { NameAr = "أجهزة الميكروبيولوجي والتعقيم", NameEn = "Microbiology & Biosafety", Slug = "microbiology-devices" },
                new EquipmentCategory { NameAr = "أجهزة الطرد المركزي والفصل", NameEn = "Centrifuges & Separation", Slug = "centrifuges" },
                new EquipmentCategory { NameAr = "المجاهر والفحص المجهري", NameEn = "Microscopy & Imaging", Slug = "microscopes" }
            );
            await context.SaveChangesAsync();
        }

        // 6. Seed Demo Facilities, Equipment, and Training Opportunities (clearly identified as demo data)

        // The reference sets are resolved before any demo row, so each demo set below can be
        // seeded on its own. FirstAsync is safe here: the guards above have just ensured them.
        var labType = await context.FacilityTypes.FirstAsync(ft => ft.Code == "PrivateLab");
        var hospitalType = await context.FacilityTypes.FirstAsync(ft => ft.Code == "PrivateHospital");

        var cairo = await context.Governorates.FirstAsync(g => g.NameAr == "القاهرة");
        var giza = await context.Governorates.FirstAsync(g => g.NameAr == "الجيزة");
        var alex = await context.Governorates.FirstAsync(g => g.NameAr == "الإسكندرية");
        var dakahlia = await context.Governorates.FirstAsync(g => g.NameAr == "الدقهلية");
        var assiut = await context.Governorates.FirstAsync(g => g.NameAr == "أسيوط");

        var specMedLab = await context.Specialties.FirstAsync(s => s.Slug == "medical-laboratories");
        var specBiotech = await context.Specialties.FirstAsync(s => s.Slug == "biotechnology");
        var specMicro = await context.Specialties.FirstAsync(s => s.Slug == "microbiology");
        var specHema = await context.Specialties.FirstAsync(s => s.Slug == "hematology");
        var specMol = await context.Specialties.FirstAsync(s => s.Slug == "molecular-biology");
        var specChem = await context.Specialties.FirstAsync(s => s.Slug == "clinical-chemistry");
        var specMedTrain = await context.Specialties.FirstAsync(s => s.Slug == "clinical-training");

        var catChem = await context.EquipmentCategories.FirstAsync(c => c.Slug == "chemistry-analyzers");
        var catHema = await context.EquipmentCategories.FirstAsync(c => c.Slug == "hematology-analyzers");
        var catMol = await context.EquipmentCategories.FirstAsync(c => c.Slug == "molecular-devices");
        var catMicro = await context.EquipmentCategories.FirstAsync(c => c.Slug == "microbiology-devices");
        var catCent = await context.EquipmentCategories.FirstAsync(c => c.Slug == "centrifuges");
        var catScope = await context.EquipmentCategories.FirstAsync(c => c.Slug == "microscopes");

        // 6a. Demo facilities. Guarded on its own: a database that already has them keeps them.
        if (!await context.Facilities.AnyAsync())
        {

            var newDeltaLab = new Facility
            {
                NameAr = "معمل الدلتا للتحاليل الطبية (نموذج تجريبي)",
                NameEn = "Delta Medical Lab (Demo)",
                DescriptionAr = "معمل تحاليل طبية خاص (نموذج تجريبي للتوضيح) يعرض كيفية تقديم الفحوصات المعملية في الكيمياء الإكلينيكية والبيولوجيا الجزيئية وأمراض الدم، مع توفير برامج تدريب عملي منظمة لطلاب الكليات الطبية والعلوم بالتنسيق المباشر مع فريق الإشراف المعملي.",
                DescriptionEn = "Demonstration private medical laboratory profile showcasing clinical chemistry, molecular biology, and hematology training opportunities.",
                FacilityTypeId = labType.Id,
                GovernorateId = giza.Id,
                CityArea = "الدقي",
                Address = "منطقة الدقي — محافظة الجيزة (عنوان توضيحي تجريبي)",
                WorkingHours = "السبت – الخميس: ٩ صباحاً – ٩ مساءً",
                SupervisionPolicyAr = "جميع الأنشطة العملية للطلاب ومشاريع التخرج تتم حصراً بحضور وإشراف أخصائيين مؤهلين داخل المعمل.",
                ApprovalStatus = "Approved",
                IsActive = true,
                IsDemoData = true,
                Contact = new FacilityContact
                {
                    Email = "demo-delta@practimed.example"
                },
                Images = new List<FacilityImage>
                {
                    new() { ImageUrl = "/images/facility_cover.svg", AltText = "صورة توضيحية لمعمل الدلتا (نموذج تجريبي)", IsCover = true, SortOrder = 1 },
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "قاعة التدريب العملي بالمعمل", IsCover = false, SortOrder = 2 }
                }
            };

            var newNileHospital = new Facility
            {
                NameAr = "مستشفى النيل التخصصي (نموذج تجريبي)",
                NameEn = "Nile Specialized Hospital (Demo)",
                DescriptionAr = "مستشفى خاص (نموذج تجريبي للتوضيح) يضم وحدات متكاملة لأمراض الدم والتحاليل السريرية والتدريب العملي الموجه لطلاب الامتياز والتخصصات الصحية تحت إشراف طاقم المستشفى.",
                DescriptionEn = "Demonstration private hospital profile offering supervised clinical laboratory and hematology training.",
                FacilityTypeId = hospitalType.Id,
                GovernorateId = cairo.Id,
                CityArea = "مدينة نصر",
                Address = "مدينة نصر — محافظة القاهرة (عنوان توضيحي تجريبي)",
                WorkingHours = "يومياً: ٨ صباحاً – ١٠ مساءً",
                SupervisionPolicyAr = "يُشترط التواجد مع مشرف الوحدة الطبية والالتزام بإجراءات السلامة ومكافحة العدوى.",
                ApprovalStatus = "Approved",
                IsActive = true,
                IsDemoData = true,
                Contact = new FacilityContact
                {
                    Email = "demo-nile@practimed.example"
                },
                Images = new List<FacilityImage>
                {
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "مختبر مستشفى النيل التخصصي (نموذج تجريبي)", IsCover = true, SortOrder = 1 }
                }
            };

            var newShifaLab = new Facility
            {
                NameAr = "معمل الشفاء المركزي (نموذج تجريبي)",
                NameEn = "Al-Shifa Central Lab (Demo)",
                DescriptionAr = "معمل تحاليل طبية خاص (نموذج تجريبي للتوضيح) متخصص في الميكروبيولوجي وزراعة البكتيريا وفحوصات المناعة، ويدعم تجارب مشاريع التخرج والباحثين تحت إشراف مباشر.",
                DescriptionEn = "Demonstration private microbiology and immunology laboratory profile in Alexandria.",
                FacilityTypeId = labType.Id,
                GovernorateId = alex.Id,
                CityArea = "سموحة",
                Address = "سموحة — محافظة الإسكندرية (عنوان توضيحي تجريبي)",
                WorkingHours = "السبت – الخميس: ٩ صباحاً – ٨ مساءً",
                SupervisionPolicyAr = "الالتزام التام بمعايير السلامة الحيوية (Biosafety) والحضور في المواعيد المحددة مع المشرف.",
                ApprovalStatus = "Approved",
                IsActive = true,
                IsDemoData = true,
                Contact = new FacilityContact
                {
                    Email = "demo-shifa@practimed.example"
                },
                Images = new List<FacilityImage>
                {
                    new() { ImageUrl = "/images/equip_microscope.jpg", AltText = "وحدة الميكروبيولوجي بمعمل الشفاء (نموذج تجريبي)", IsCover = true, SortOrder = 1 }
                }
            };

            var newSalamHospital = new Facility
            {
                NameAr = "مستشفى السلام الخاص (نموذج تجريبي)",
                NameEn = "Al-Salam Private Hospital (Demo)",
                DescriptionAr = "مستشفى خاص (نموذج تجريبي للتوضيح) في محافظة الدقهلية يوفر إمكانية الاطلاع العملي على أجهزة فصل العينات والتحاليل المعملية الأساسية لطلاب الجامعات والباحثين.",
                DescriptionEn = "Demonstration private hospital profile in Mansoura, Dakahlia.",
                FacilityTypeId = hospitalType.Id,
                GovernorateId = dakahlia.Id,
                CityArea = "المنصورة",
                Address = "المنصورة — محافظة الدقهلية (عنوان توضيحي تجريبي)",
                WorkingHours = "السبت – الخميس: ٩ صباحاً – ٩ مساءً",
                SupervisionPolicyAr = "إتاحة الأجهزة تتم بالتنسيق المسبق مع مسؤول المعمل وبحضور المشرف الفني.",
                ApprovalStatus = "Approved",
                IsActive = true,
                IsDemoData = true,
                Contact = new FacilityContact
                {
                    Email = "demo-salam@practimed.example"
                },
                Images = new List<FacilityImage>
                {
                    new() { ImageUrl = "/images/facility_cover.svg", AltText = "مستشفى السلام الخاص (نموذج تجريبي)", IsCover = true, SortOrder = 1 }
                }
            };

            var newUpperEgyptLab = new Facility
            {
                NameAr = "معمل الصعيد التخصصي للتحاليل (نموذج تجريبي)",
                NameEn = "Upper Egypt Specialized Lab (Demo)",
                DescriptionAr = "معمل تحاليل خاص (نموذج تجريبي للتوضيح) يخدم طلاب التخصصات الطبية والعلوم في صعيد مصر للتدريب على أساسيات سحب العينات والتحاليل الكيميائية تحت إشراف.",
                DescriptionEn = "Demonstration private medical laboratory serving students in Assiut.",
                FacilityTypeId = labType.Id,
                GovernorateId = assiut.Id,
                CityArea = "حي شرق أسيوط",
                Address = "حي شرق — محافظة أسيوط (عنوان توضيحي تجريبي)",
                WorkingHours = "السبت – الخميس: ١٠ صباحاً – ٨ مساءً",
                SupervisionPolicyAr = "يشترط إثبات القيد الجامعي والحضور ضمن المجموعات التدريبية المنسقة مسبقاً.",
                ApprovalStatus = "Approved",
                IsActive = true,
                IsDemoData = true,
                Contact = new FacilityContact
                {
                    Email = "demo-assiut@practimed.example"
                },
                Images = new List<FacilityImage>
                {
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "معمل الصعيد التخصصي (نموذج تجريبي)", IsCover = true, SortOrder = 1 }
                }
            };

            context.Facilities.AddRange(newDeltaLab, newNileHospital, newShifaLab, newSalamHospital, newUpperEgyptLab);
            await context.SaveChangesAsync();
        }

        // Read the facilities back from the store instead of reusing the objects above, so the
        // equipment and training sets can be completed when the facilities already existed.
        var deltaLab = await context.Facilities.FirstAsync(f => f.NameAr == "معمل الدلتا للتحاليل الطبية (نموذج تجريبي)");
        var nileHospital = await context.Facilities.FirstAsync(f => f.NameAr == "مستشفى النيل التخصصي (نموذج تجريبي)");
        var shifaLab = await context.Facilities.FirstAsync(f => f.NameAr == "معمل الشفاء المركزي (نموذج تجريبي)");
        var salamHospital = await context.Facilities.FirstAsync(f => f.NameAr == "مستشفى السلام الخاص (نموذج تجريبي)");
        var upperEgyptLab = await context.Facilities.FirstAsync(f => f.NameAr == "معمل الصعيد التخصصي للتحاليل (نموذج تجريبي)");

        // 6b. Demo equipment.
        if (!await context.Equipment.AnyAsync())
        {

            // Seed Equipment
            var eqChem = new Equipment
            {
                NameAr = "جهاز تحليل الكيمياء الإكلينيكية الآلي (Automated Chemistry Analyzer)",
                NameEn = "Automated Clinical Chemistry Analyzer",
                DescriptionAr = "جهاز تحليل كيمياء الدم الآلي بالكامل، يُستخدم في إجراء الفحوصات الروتينية والمتخصصة لوظائف الكبد والكلى ومستويات السكر والدهون، ومتاح لطلاب التخصصات الطبية ومشاريع التخرج للتعرف العملي على آلية التشغيل والمعايرة تحت إشراف أخصائي المعمل.",
                FacilityId = deltaLab.Id,
                CategoryId = catChem.Id,
                SpecialtyId = specChem.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح للتدريب بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "يتم تشغيل الجهاز واستخدامه حصراً بحضور وإشراف أخصائي التحاليل الطبية المناوب بالمعمل.",
                UsageRequirementsAr = "إحضار كارنيه الكلية أو خطاب ترشيح مشروع التخرج، والالتزام بارتداء البالطو الطبي وقفازات الحماية.",
                CapabilitiesText = "قياس التفاعلات الضوئية (Photometric & Turbidimetric)\nمعالجة آلية للعينات والكواشف مع نظام غسيل ذاتي\nمعايرة جودة يومية (Internal Quality Control)\nمعدل قراءة قياسي مناسب للتجارب البحثية والعملية",
                ApplicationsText = "تحاليل وظائف الكبد والكلى والإنزيمات\nقياسات السكر التراكمي والدهون الثلاثية والكوليسترول\nمناسب لتجارب مشاريع التخرج في الكيمياء الحيوية\nفهم أخطاء ما قبل التحليل وكيفية تلافيها معملياً",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/equip_chemistry_analyzer.jpg", AltText = "جهاز تحليل الكيمياء الإكلينيكية الآلي", IsPrimary = true, SortOrder = 1 },
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "بيئة المعمل والتدريب تحت إشراف", IsPrimary = false, SortOrder = 2 },
                    new() { ImageUrl = "/images/equip_centrifuge.jpg", AltText = "وحدة تحضير العينات المرافقة", IsPrimary = false, SortOrder = 3 }
                }
            };

            var eqCentrifuge = new Equipment
            {
                NameAr = "جهاز الطرد المركزي المعملي (Benchtop Centrifuge)",
                NameEn = "Benchtop Laboratory Centrifuge",
                DescriptionAr = "جهاز طرد مركزي رقمي لفصل مكونات الدم والبلازما والسيروم والعينات البيولوجية بدقة عالية، متاح للاستخدام البحثي ومشاريع التخرج لطلاب العلوم الطبية والتكنولوجيا الحيوية.",
                FacilityId = salamHospital.Id,
                CategoryId = catCent.Id,
                SpecialtyId = specMedLab.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح لمشاريع التخرج بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "يتم التشغيل تحت متابعة فني المعمل للتأكد من توازن الأنابيب وضبط سرعة الدوران (RPM).",
                UsageRequirementsAr = "موافقة مشرف مشروع التخرج والالتزام بإجراءات السلامة الحيوية.",
                CapabilitiesText = "تحكم رقمي في السرعة والزمن\nأنظمة أمان لقفل الغطاء أثناء التشغيل\nمناسب لأنابيب الفصل المعملية القياسية",
                ApplicationsText = "فصل السيروم والبلازما لتحاليل الكيمياء\nتحضير العينات لتجارب التكنولوجيا الحيوية\nفصل الرواسب الخلوية في الأبحاث الطلابية",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/equip_centrifuge.jpg", AltText = "جهاز الطرد المركزي المعملي", IsPrimary = true, SortOrder = 1 },
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "بيئة المختبر", IsPrimary = false, SortOrder = 2 }
                }
            };

            var eqHema = new Equipment
            {
                NameAr = "جهاز تحليل صورة الدم الكاملة (Hematology Analyzer CBC)",
                NameEn = "Automated Hematology Analyzer",
                DescriptionAr = "جهاز عدّ الدم الآلي (5-Part Differential) لتحليل مكونات الدم الكاملة، متاح للتعريف العملي والتدريب الموجه لطلاب أمراض الدم والمختبرات الطبية.",
                FacilityId = nileHospital.Id,
                CategoryId = catHema.Id,
                SpecialtyId = specHema.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح للتدريب بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "التشغيل والملاحظة العملية تتم بمرافقة أخصائي أمراض الدم المناوب.",
                UsageRequirementsAr = "التسجيل المسبق للزيارة وإحضار إثبات الهوية الجامعية والبالطو الطبي.",
                CapabilitiesText = "تحليل تعداد خلايا الدم الحمراء والبيضاء والصفائح\nتمييز خلايا الدم البيضاء خماسي الأجزاء\nقراءة منحنيات التوزيع الخلوي (Histograms)",
                ApplicationsText = "التدريب على قراءة وتفسير نتائج صورة الدم الكاملة\nالتحقق من العينات غير الطبيعية ومقارنتها بالفحص المجهري\nتطبيقات الجودة الداخلية لوحدة أمراض الدم",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/training_hematology.jpg", AltText = "جهاز تحليل صورة الدم الكاملة", IsPrimary = true, SortOrder = 1 },
                    new() { ImageUrl = "/images/equip_chemistry_analyzer.jpg", AltText = "قسم التحاليل الآلية", IsPrimary = false, SortOrder = 2 }
                }
            };

            var eqMicroscope = new Equipment
            {
                NameAr = "ميكروسكوب ثنائي العدسات للفحص البكتريولوجي (Binocular Microscope)",
                NameEn = "Binocular Microbiology Microscope",
                DescriptionAr = "ميكروسكوب ضوئي عالي الدقة مزود بعدسات زيتية لفحص الصبغات البكتيرية والعينات الميكروبيولوجية والطفيليات ضمن وحدة الميكروبيولوجي.",
                FacilityId = shifaLab.Id,
                CategoryId = catScope.Id,
                SpecialtyId = specMicro.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح للتدريب بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "إشراف مستمر من أخصائي الميكروبيولوجي أثناء التعامل مع الشرائح المصبوغة.",
                UsageRequirementsAr = "ارتداء المعطف الطبي والقفازات والالتزام بتعليمات تنظيف العدسة الزيتية.",
                CapabilitiesText = "عدسات تكبير متعددة حتى 1000x بالزيت\nإضاءة LED متجانسة عالية الوضوح\nمنصة حركة ميكانيكية دقيقة للشرائح",
                ApplicationsText = "فحص شرائح صبغة جرام (Gram Stain)\nالتدريب على فحص رواسب البول والطفيليات\nمشاريع التخرج في تصنيف المستعمرات البكتيرية",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/equip_microscope.jpg", AltText = "ميكروسكوب ثنائي العدسات للفحص البكتريولوجي", IsPrimary = true, SortOrder = 1 },
                    new() { ImageUrl = "/images/training_microbiology.jpg", AltText = "وحدة الميكروبيولوجي", IsPrimary = false, SortOrder = 2 }
                }
            };

            var eqPcr = new Equipment
            {
                NameAr = "جهاز التفاعل المتسلسل للبوليميراز (Thermal Cycler PCR)",
                NameEn = "PCR Thermal Cycler System",
                DescriptionAr = "جهاز تضخيم الحمض النووي (PCR) المخصص لتجارب البيولوجيا الجزيئية والتكنولوجيا الحيوية، متاح للباحثين وطلاب مشاريع التخرج بالتنسيق مع وحدة الجزيئية.",
                FacilityId = deltaLab.Id,
                CategoryId = catMol.Id,
                SpecialtyId = specMol.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح لمشاريع التخرج بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "يشترط وجود مشرف وحدة البيولوجيا الجزيئية أثناء برمجة الدورات الحرارية.",
                UsageRequirementsAr = "خطاب موافقة على المشروع البحثي من الكلية والالتزام ببروتوكول منع التلوث.",
                CapabilitiesText = "تحكم حراري دقيق متعدد المراحل (Gradient Thermal Cycling)\nسعة 96 بئراً للعينات\nشاشة برمجة رقمية لبروتوكولات التضخيم",
                ApplicationsText = "تجارب مشاريع التخرج في البيولوجيا الجزيئية والتكنولوجيا الحيوية\nتضخيم الجينات وفحص العينات الجزيئية\nالتدريب العملي على ضبط درجات حرارة الالتحام",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/training_molecular.jpg", AltText = "جهاز PCR Thermal Cycler", IsPrimary = true, SortOrder = 1 }
                }
            };

            var eqBiosafety = new Equipment
            {
                NameAr = "كابينة الأمان الحيوي للزراعة البكتيرية (Biosafety Cabinet Class II)",
                NameEn = "Class II Biosafety Cabinet",
                DescriptionAr = "كابينة أمان حيوي معقمة لتوفير بيئة عمل آمنة عند التعامل مع المزارع البكتيرية وتحضير الأوساط الغذائية للعينات الميكروبيولوجية.",
                FacilityId = shifaLab.Id,
                CategoryId = catMicro.Id,
                SpecialtyId = specBiotech.Id,
                IsAvailable = true,
                AvailabilityLabelAr = "متاح للتدريب بإشراف",
                IsSupervised = true,
                SupervisionInfoAr = "العمل داخل الكابينة يتم فقط بعد التدريب على التعقيم وتحت إشراف الأخصائي.",
                UsageRequirementsAr = "تجهيز المريول المعملي والقفازات وموافقة المعمل المسبقة.",
                CapabilitiesText = "تدفق هواء صفائحي معقم بمرشحات HEPA\nواجهة زجاجية واقية ونظام تعقيم UV\nمساحة عمل من الستانلس ستيل المقاوم للتآكل",
                ApplicationsText = "زراعة العينات على أطباق الأجار بأمان\nتحضير المحاليل المعقمة لتجارب التكنولوجيا الحيوية\nاختبارات الحساسية للمضادات الحيوية",
                IsDemoData = true,
                Images = new List<EquipmentImage>
                {
                    new() { ImageUrl = "/images/equip_microscope.jpg", AltText = "كابينة الأمان الحيوي والميكروسكوب", IsPrimary = true, SortOrder = 1 }
                }
            };

            context.Equipment.AddRange(eqChem, eqCentrifuge, eqHema, eqMicroscope, eqPcr, eqBiosafety);
            await context.SaveChangesAsync();
        }

        // 6c. Demo training opportunities.
        if (!await context.TrainingOpportunities.AnyAsync())
        {

            // Seed Training Opportunities
            var trMolecular = new TrainingOpportunity
            {
                TitleAr = "تدريب عملي على تقنية PCR واستخلاص الحمض النووي",
                TitleEn = "Hands-on PCR & Nucleic Acid Extraction Training",
                DescriptionAr = "برنامج تدريبي عملي مكثف موجه لطلاب علوم المختبرات الطبية والتكنولوجيا الحيوية، يركز على الخطوات الفعلية داخل معمل البيولوجيا الجزيئية من استخلاص العينات وحتى قراءة النتائج على جهاز التفاعل المتسلسل (PCR).",
                FacilityId = deltaLab.Id,
                SpecialtyId = specMol.Id,
                EquipmentCoveredAr = "جهاز Thermal Cycler PCR، أجهزة الطرد المركزي الدقيقة، الماصات الدقيقة (Micropipettes)، ووحدة الفصل الكهربائي للهلام.",
                LearningObjectivesText = "استخلاص الحمض النووي (DNA/RNA Extraction) يدوياً وبالمحاليل القياسية\nتحضير خليط التفاعل (Master Mix) واستخدام الماصات الدقيقة (Micropipettes)\nبرمجة جهاز Thermal Cycler وقراءة النتائج باستخدام Gel Electrophoresis\nإجراءات منع التلوث المتبادل والسلامة الحيوية داخل المعمل",
                SupervisionDetailsAr = "تحت إشراف مباشر من رئيس وحدة البيولوجيا الجزيئية بالمعمل.",
                RequirementsAr = "طلاب الفرقة الثالثة أو الرابعة أو خريجو التخصصات الطبية والعلوم الحيوية.",
                DurationAr = "٤ أسابيع",
                ScheduleAr = "يومان أسبوعياً — مدة التدريب ٤ أسابيع (يتم تأكيد المواعيد مع المعمل)",
                AttendanceModeAr = "حضوري بالمعمل",
                CertificateInfoAr = "يمنح المعمل شهادة حضور وإتمام تدريب عملي صادرة عنه (غير مرتبطة باعتماد حكومي).",
                IsAvailable = true,
                IsSupervised = true,
                IsDemoData = true,
                Images = new List<TrainingImage>
                {
                    new() { ImageUrl = "/images/training_molecular.jpg", AltText = "جهاز PCR ومستلزمات البيولوجيا الجزيئية", IsPrimary = true, SortOrder = 1 }
                }
            };

            var trHematology = new TrainingOpportunity
            {
                TitleAr = "تحاليل أمراض الدم وتشغيل جهاز CBC تحت إشراف",
                TitleEn = "Hematology & CBC Analyzer Practical Training",
                DescriptionAr = "فرصة تدريب عملي داخل قسم أمراض الدم بمستشفى خاص لاكتساب الخبرة الميدانية في سحب وفحص عينات الدم، تشغيل جهاز صورة الدم الكاملة، وإعداد أفلام الدم المجهرية.",
                FacilityId = nileHospital.Id,
                SpecialtyId = specHema.Id,
                EquipmentCoveredAr = "جهاز تحليل صورة الدم (Hematology Analyzer CBC) والميكروسكوب الضوئي لفحص أفلام الدم.",
                LearningObjectivesText = "التعرف على أنابيب سحب الدم المانعة للتجلط وأخطاء ما قبل التحليل\nتشغيل ومعايرة جهاز CBC وقراءة المؤشرات والمنحنيات\nإعداد وصبغ أفلام الدم (Blood Film) وفحصها مجهرياً\nالتمييز المبدئي لأنواع الأنيميا والتغيرات الخلوية",
                SupervisionDetailsAr = "إشراف مباشر من أخصائيي أمراض الدم داخل معمل المستشفى.",
                RequirementsAr = "طلاب كليات الطب، العلوم الطبية التطبيقية، الصيدلة، والعلوم.",
                DurationAr = "٣ أسابيع",
                ScheduleAr = "٣ أيام أسبوعياً — صباحاً (يتم التنسيق مباشرة مع منسق التدريب)",
                AttendanceModeAr = "حضوري بالمستشفى",
                CertificateInfoAr = "إفادة تدريب عملي صادرة من إدارة المستشفى عند الطلب.",
                IsAvailable = true,
                IsSupervised = true,
                IsDemoData = true,
                Images = new List<TrainingImage>
                {
                    new() { ImageUrl = "/images/training_hematology.jpg", AltText = "جهاز تحليل صورة الدم الكاملة", IsPrimary = true, SortOrder = 1 }
                }
            };

            var trMicrobiology = new TrainingOpportunity
            {
                TitleAr = "ورشة زراعة البكتيريا واختبارات الحساسية للمضادات",
                TitleEn = "Bacterial Culture & Antibiotic Susceptibility Workshop",
                DescriptionAr = "تدريب عملي تطبيقي على عزل وزراعة العينات البكتيرية على الأوساط الغذائية المختلفة، إجراء الصبغات التفريقية، وتنفيذ اختبارات الحساسية للمضادات الحيوية وفق المعايير المعملية.",
                FacilityId = shifaLab.Id,
                SpecialtyId = specMicro.Id,
                EquipmentCoveredAr = "كابينة الأمان الحيوي، الحضانات البكتيرية، والميكروسكوب ثنائي العدسات.",
                LearningObjectivesText = "تحضير وتعقيم الأوساط الغذائية (Culture Media)\nتخطيط العينات على أطباق الأجار (Streaking Technique)\nصبغة جرام والفحص المجهري للمستعمرات\nتطبيق اختبار الحساسية بطريقة الأقراص وقراءة مناطق التثبيط",
                SupervisionDetailsAr = "تحت إشراف أخصائي الميكروبيولوجي الإكلينيكي بالمعمل.",
                RequirementsAr = "طلاب وخريجو تخصصات الميكروبيولوجي، الطب، الصيدلة، والعلوم الطبية.",
                DurationAr = "٦ أسابيع",
                ScheduleAr = "يومان أسبوعياً لمدة ٦ أسابيع",
                AttendanceModeAr = "حضوري بالمعمل",
                CertificateInfoAr = "شهادة إتمام تدريب مقدمة من المعمل.",
                IsAvailable = true,
                IsSupervised = true,
                IsDemoData = true,
                Images = new List<TrainingImage>
                {
                    new() { ImageUrl = "/images/training_microbiology.jpg", AltText = "مختبر الميكروبيولوجي وزراعة البكتيريا", IsPrimary = true, SortOrder = 1 }
                }
            };

            var trClinicalChem = new TrainingOpportunity
            {
                TitleAr = "أساسيات الكيمياء الإكلينيكية وضبط الجودة المعملية",
                TitleEn = "Clinical Chemistry & Quality Control Basics",
                DescriptionAr = "برنامج تطبيقي للطلاب للتدرب على فحوصات وظائف الكبد والكلى والدهون والسكر باستخدام أجهزة التحليل الآلية ونصف الآلية مع تطبيق مبادئ ضبط الجودة.",
                FacilityId = upperEgyptLab.Id,
                SpecialtyId = specChem.Id,
                EquipmentCoveredAr = "جهاز قياس الطيف الضوئي (Spectrophotometer) وأجهزة التحليل الكيميائي.",
                LearningObjectivesText = "تحضير العينات وضبط معاملات الأجهزة الكيميائية\nإجراء فحوصات وظائف الكبد والكلى وصورة الدهون\nمراقبة الجودة اليومية واكتشاف الانحرافات المعملية",
                SupervisionDetailsAr = "إشراف أخصائي الكيمياء الإكلينيكية بالمعمل.",
                RequirementsAr = "طلاب السنوات النهائية والخريجون في التخصصات الطبية والصحية.",
                DurationAr = "٤ أسابيع",
                ScheduleAr = "يومان أسبوعياً — بالتنسيق المباشر مع المعمل",
                AttendanceModeAr = "حضوري بالمعمل",
                CertificateInfoAr = "شهادة حضور تدريبية من المعمل.",
                IsAvailable = true,
                IsSupervised = true,
                IsDemoData = true,
                Images = new List<TrainingImage>
                {
                    new() { ImageUrl = "/images/equip_chemistry_analyzer.jpg", AltText = "تدريب الكيمياء الإكلينيكية", IsPrimary = true, SortOrder = 1 }
                }
            };

            var trMedicalBasics = new TrainingOpportunity
            {
                TitleAr = "التدريب التأسيسي في سحب العينات ومهارات المعمل السريري",
                TitleEn = "Phlebotomy & Clinical Lab Foundations",
                DescriptionAr = "برنامج تعريفي وعملي لطلاب السنوات الأولى والتمريض والمختبرات الطبية يغطي أساسيات سحب العينات الآمن والتعامل مع المريض وتصنيف الأنابيب.",
                FacilityId = salamHospital.Id,
                SpecialtyId = specMedTrain.Id,
                EquipmentCoveredAr = "وحدة سحب العينات وجهاز الطرد المركزي لفصل العينات.",
                LearningObjectivesText = "مبادئ مكافحة العدوى والتخلص الآمن من النفايات الطبية\nالتعرف على أنواع أنابيب التحاليل وترتيب السحب\nالتشغيل الآمن لجهاز الطرد المركزي وفصل العينات",
                SupervisionDetailsAr = "إشراف طاقم المعمل والتمريض المؤهل بالمستشفى.",
                RequirementsAr = "طلاب التمريض والمختبرات الطبية والطب والعلوم الصحية.",
                DurationAr = "أسبوعان",
                ScheduleAr = "٣ أيام أسبوعياً لمدة أسبوعين",
                AttendanceModeAr = "حضوري بالمستشفى",
                CertificateInfoAr = "إفادة حضور من المستشفى.",
                IsAvailable = true,
                IsSupervised = true,
                IsDemoData = true,
                Images = new List<TrainingImage>
                {
                    new() { ImageUrl = "/images/hero_lab_training.jpg", AltText = "تدريب عملي لطلاب التخصصات الطبية", IsPrimary = true, SortOrder = 1 }
                }
            };

            context.TrainingOpportunities.AddRange(trMolecular, trHematology, trMicrobiology, trClinicalChem, trMedicalBasics);
            await context.SaveChangesAsync();
        }
    }
}
