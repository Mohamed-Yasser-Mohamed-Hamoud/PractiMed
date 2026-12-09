# PractiMed — منصة التدريب العملي والأجهزة الطبية في مصر

**Tagline:** *Connect. Explore. Practice.*

PractiMed is an Egyptian web platform connecting students and researchers in medical and healthcare-related specialties with private medical laboratories and private hospitals for supervised practical training and academic/research equipment access.

> **Current MVP Business Rule (Phase 1):** PractiMed is 100% free for students and facilities. There are **no prices, no monetary amounts, no subscriptions, no checkout, and no payment processing** anywhere in the platform. Students communicate directly with facilities via declared contact channels.

---

## 1. Required Tools

- Windows 11
- Node.js 26.14.0 (`npm` 11.21.3)
- Angular CLI 22.3.0
- .NET SDK 10.0.403 (.NET 10 LTS)
- Microsoft SQL Server 2022 Developer Edition (64-bit, Default Instance `localhost`, Windows Authentication)
- Git 2.53.0
- SQL Server Management Studio (SSMS)

---

## 2. Project Structure

```text
PractiMed/
├── design-reference/              # Original Stitch UI/UX prototype (read-only)
├── frontend/
│   └── practimed-web/             # Angular 22 standalone application (Arabic RTL default)
├── backend/
│   ├── PractiMed.slnx             # .NET 10 solution
│   ├── src/PractiMed.Api/         # ASP.NET Core Web API + EF Core 10 + SQL Server
│   └── tests/PractiMed.Tests/     # xUnit unit & service tests
├── docs/                          # Architecture, DB, API, design mapping, phases, decisions
├── .gitignore
└── README.md
```

---

## 3. SQL Server Setup & Database Configuration

- **Server:** `localhost` (SQL Server 2022 Default Instance `MSSQLSERVER`)
- **Database:** `PractiMedDb`
- **Authentication:** Windows Authentication (`Trusted_Connection=True`)
- **Configuration File:** `backend/src/PractiMed.Api/appsettings.json` (`ConnectionStrings:DefaultConnection`)

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=PractiMedDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;MultipleActiveResultSets=True"
}
```

### Entity Framework Core Migrations

```powershell
cd "D:\work\Projects\real project\PractiMed\backend\src\PractiMed.Api"
dotnet ef migrations add InitialCreate
dotnet ef database update
```

On startup in `Development` mode, `Program.cs` also runs `db.Database.MigrateAsync()` and `DbInitializer.SeedAsync(db)` to seed:
- All **27 Egyptian governorates**
- Medical specialties (`المختبرات الطبية`, `التكنولوجيا الحيوية`, `الميكروبيولوجي`, `أمراض الدم`, `البيولوجيا الجزيئية`, `الكيمياء الإكلينيكية`, `التدريب الطبي`)
- Equipment categories and facility types (`PrivateLab`, `PrivateHospital` — no government institutions)
- Clearly marked demonstration facilities, equipment, and practical training opportunities (`IsDemoData = true`)

---

## 4. How to Run the Backend (.NET 10 API)

```powershell
cd "D:\work\Projects\real project\PractiMed\backend"
dotnet run --project src/PractiMed.Api/PractiMed.Api.csproj
```

- **API Base URL:** `http://localhost:5206/api`
- **Swagger UI (Development):** `http://localhost:5206/swagger`

---

## 5. How to Run the Frontend (Angular 22)

```powershell
cd "D:\work\Projects\real project\PractiMed\frontend\practimed-web"
npm install
npx ng serve
```

- **Frontend URL:** `http://localhost:4200`

---

## 6. How to Run Tests

### Backend (.NET xUnit)
```powershell
cd "D:\work\Projects\real project\PractiMed\backend"
dotnet test
```

### Frontend (Angular Build & Vitest Unit Tests)
```powershell
cd "D:\work\Projects\real project\PractiMed\frontend\practimed-web"
npx ng build
npx ng test --watch=false
```

---

## 7. Current Implementation Status

- **Phase 0 (Inspection & Foundation):** Completed — Stitch design inspected, Angular 22 + .NET 10 + EF Core 10 + SQL Server 2022 configured, RTL typography & design tokens established, `PractiMedDb` migrated and seeded.
- **Phase 1 (Public Student Experience):** Completed — Homepage, Search & Explore (backend search, filters, sorting, pagination), Equipment Details, Practical Training Details, Facilities Directory, and Facility Profile connected to real SQL Server data.
- **Phase 2 (Provider Portal):** Planned (see `docs/development-phases.md`).
- **Phase 3 (Administration Portal):** Planned (see `docs/development-phases.md`).
