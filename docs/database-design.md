# PractiMed Database Design (`PractiMedDb`)

## 1. Design Principles

- **Database Engine:** Microsoft SQL Server 2022 Developer Edition (`localhost`, Windows Authentication).
- **ORM:** Entity Framework Core 10 Code First (`Microsoft.EntityFrameworkCore.SqlServer`).
- **Zero Monetization:** No price, fee, currency, amount, payment, invoice, or subscription columns exist anywhere in the schema.
- **Private Providers Only:** `FacilityTypes` only includes `PrivateLab` (`معمل تحاليل طبية خاص`) and `PrivateHospital` (`مستشفى خاص`). Government institutions are excluded.
- **27 Egyptian Governorates:** Seeded once into `Governorates` and shared across search, facility listings, and profiles.

## 2. Tables & Relationships

| Table | Purpose | Key Constraints & Relationships |
|---|---|---|
| `Roles` | Platform user roles (`Student`, `Provider`, `Admin`) | Unique index on `Name` |
| `Users` | Future provider/admin accounts (Phase 2/3) | Unique index on `Email`; FK `RoleId -> Roles.Id` |
| `Governorates` | All 27 Egyptian governorates | Unique index on `NameAr`; indexed `SortOrder` |
| `Specialties` | Medical & laboratory specialties | Unique indexes on `NameAr`, `Slug` |
| `EquipmentCategories` | Medical equipment categories | Unique indexes on `NameAr`, `Slug` |
| `FacilityTypes` | `PrivateLab`, `PrivateHospital` | Unique index on `Code` |
| `Facilities` | Private labs and private hospitals | FKs `FacilityTypeId`, `GovernorateId`, `OwnerUserId`; composite index `(IsActive, ApprovalStatus)` |
| `FacilityContacts` | 1-to-1 facility contact details (phone, WhatsApp, email, website) | Unique FK `FacilityId -> Facilities.Id` (Cascade delete) |
| `FacilityImages` | Facility photos & cover images | FK `FacilityId -> Facilities.Id` (Cascade delete) |
| `Equipment` | Medical & lab equipment available for supervised access | FKs `FacilityId`, `CategoryId`, `SpecialtyId`; index `(IsAvailable, IsSupervised)` |
| `EquipmentImages` | Equipment gallery images | FK `EquipmentId -> Equipment.Id` (Cascade delete) |
| `TrainingOpportunities` | Practical training programs & workshops | FKs `FacilityId`, `SpecialtyId`; index `(IsAvailable, IsSupervised)` |
| `TrainingImages` | Training cover & gallery images | FK `TrainingOpportunityId -> TrainingOpportunities.Id` (Cascade delete) |
| `Reports` | Future moderation & support reports (Phase 3) | Indexed PK `Id`, `TargetType`, `TargetId`, `Status` |

## 3. Demo Seed Data Policy

- All development seed records have `IsDemoData = true` and facility names clearly labeled `(نموذج تجريبي)`.
- No real facility names or invented phone/WhatsApp numbers are seeded in demo data.
- `ContactPanelComponent` in Angular renders `tel:` and `https://wa.me/` links **only** when valid contact numbers exist in `FacilityContacts`.
