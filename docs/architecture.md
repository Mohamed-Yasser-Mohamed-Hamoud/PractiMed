# PractiMed System Architecture

## 1. High-Level Architecture

PractiMed follows a clean three-tier separation:

1. **Presentation Layer (`frontend/practimed-web`)**
   - Angular 22 with Standalone Components, strict TypeScript (`strict: true`, `strictTemplates: true`), Reactive Forms, Angular Router with lazy-loaded routes, and `HttpClient`.
   - Default `lang="ar"` and `dir="rtl"` with `IBM Plex Sans Arabic`, `IBM Plex Sans`, and `IBM Plex Mono`.
   - Styled purely via local SCSS design tokens (`src/styles/_tokens.scss`, `src/styles.scss`, `src/styles/_detail-layout.scss`) derived from Stitch `design_system.md` (no Tailwind CDN).

2. **Application & API Layer (`backend/src/PractiMed.Api`)**
   - ASP.NET Core Web API on .NET 10 LTS.
   - Organized into `Controllers/`, `Services/`, `DTOs/`, `Entities/`, `Data/`, and `Middleware/`.
   - Strict separation between EF Core entities (`Entities/`) and API contracts (`DTOs/`).
   - Server-side validation (`ApiController` + `InvalidModelStateResponseFactory`) and centralized error handling (`GlobalExceptionMiddleware`).
   - CORS configured for local Angular development (`http://localhost:4200`).

3. **Persistence Layer (Microsoft SQL Server 2022)**
   - Database `PractiMedDb` on `localhost` using Windows Authentication.
   - Entity Framework Core 10 Code First with explicit Fluent API configuration, indexes, foreign keys, and migrations.

## 2. Frontend Feature Organization

- `core/models/`: Strongly typed TypeScript interfaces matching backend DTOs.
- `core/services/`: `PractiMedApiService` (HTTP communication) and `LanguageService` (RTL/LTR direction helper).
- `shared/components/`: Reusable UI components (`HeaderComponent`, `FooterComponent`, `TrustBannerComponent`, `ContactPanelComponent`, `PaginationComponent`, `StateFeedbackComponent`, `NotFoundPageComponent`).
- `features/home/`: Landing page with hero search, specialty grid, featured training & equipment, how-it-works, and Phase 2 provider notice.
- `features/search/`: Search & Explore page synced with URL query parameters, desktop filter sidebar, mobile filter bottom sheet, active filter chips, sorting, and pagination.
- `features/equipment/`: Equipment details page with interactive image gallery, capabilities/applications, supervision & requirements, contact panel, and related equipment.
- `features/training/`: Practical training details page with learning objectives, equipment covered, schedule/supervision/certificate info, contact panel, and related trainings.
- `features/facilities/`: Facilities directory (`/facilities`) and tabbed facility profile (`/facilities/:id`).
- `features/provider/` & `features/admin/`: Reserved architectural boundaries for Phase 2 and Phase 3.
