# PractiMed Technical Decisions

1. **Pure Local SCSS Tokens Instead of Tailwind CDN**
   - Stitch prototypes use Tailwind via CDN (`cdn.tailwindcss.com`). Per project rules, Tailwind CDN was not used. Instead, all color, spacing, radius, and typography tokens from `design_system.md` were codified in `src/styles/_tokens.scss` and `src/styles.scss` with responsive CSS Grid/Flexbox layouts.

2. **Local Visual Assets (`public/images/`)**
   - The Stitch HTML references external `lh3.googleusercontent.com/aida/...` URLs which require Google authentication and fail in unauthenticated browsers. We extracted the Stitch brand logos (`practimed_logo.png`, `practimed_symbol.png`) and placed local clinical laboratory and equipment images under `frontend/practimed-web/public/images/` so all seeded records render reliably with zero broken image paths.

3. **Zero Monetization Enforcement Across Layers**
   - Even though `design_system.md` line 262 and some Stitch cards mention `ج.م` fees, Section 5 of the project brief overrides this completely. No price/fee/currency/payment properties exist in EF Core entities, SQL Server tables, API DTOs, or Angular models/templates.

4. **Safe Contact Link Rendering**
   - Demo facilities do not invent fake phone or WhatsApp numbers (`PhoneNumber = null`, `WhatsAppNumber = null`). `ContactPanelComponent` validates phone/WhatsApp digits before rendering `tel:` or `https://wa.me/` links, and clearly informs users when viewing demonstration data.

5. **Server-Side Search & Pagination (`GET /api/search`)**
   - Rather than fetching all records to Angular and filtering on the client, `CatalogService.SearchAsync` performs keyword matching, governorate/specialty/category/facility-type/supervision filtering, sorting, and pagination directly on SQL Server through EF Core 10.

6. **.NET 10 `.slnx` Solution + Swashbuckle OpenAPI Alignment**
   - .NET 10 SDK defaults `dotnet new sln` to `PractiMed.slnx`. We removed the duplicate `Microsoft.AspNetCore.OpenApi` template package so `Swashbuckle.AspNetCore` 11.0.1 restores cleanly without `NU1107` version conflicts and serves Swagger UI at `/swagger`.
