# Stitch Design Mapping (`stitch_medtrain_egypt_ui_ux_prototype`)

The extracted Stitch folder contains `design_system.md` and **58 screen folders** (desktop and mobile pairs).

## 1. Visual Identity & Design Tokens Preserved

- **Brand:** `PractiMed` (*Connect. Explore. Practice.*), Arabic RTL (`dir="rtl"`) default with optional LTR toggle.
- **Colors:** Primary `#002747`, Primary Container `#0F3D66`, Secondary `#006A61`, Secondary Container `#86F2E4`, Surface `#F8F9FF`, Card Surface `#FFFFFF`, Outline Variant `#C2C7CF`.
- **Typography:** `IBM Plex Sans Arabic`, `IBM Plex Sans`, `IBM Plex Mono`, and `Material Symbols Outlined`.
- **Assets:** Extracted Stitch logos (`practimed_logo.png`, `practimed_symbol.png`) and locally generated medical lab/equipment imagery stored under `frontend/practimed-web/public/images/` (replacing ephemeral Google AIDA URLs).

## 2. MVP Overrides Applied (Per Business Rules)

- Removed all monetary amounts (`ج.م`), `رسوم التدريب`, `التكلفة`, and any paid/featured placement concepts.
- Replaced pricing slots on cards and detail sidebars with `"تواصل مع المعمل لمعرفة التفاصيل"`.
- Removed placeholder phone/WhatsApp links where no real facility contact exists; `tel:` and `wa.me` links render strictly when valid numbers exist in SQL Server.
- Replaced fake client-side provider registration modals on the homepage with a clear Phase 2 informational notice modal.

## 3. Screen-to-Route Mapping

### Phase 1 — Implemented Public Student Screens (10 Stitch Variants -> 5 Angular Features)

| Stitch Screens (Desktop + Mobile) | Angular Route | Component | Purpose & Key Elements |
|---|---|---|---|
| `home_desktop`, `home_mobile` | `/` | `HomeComponent` | Hero search bar, quick chips, 7 specialty cards, featured training & equipment cards, how-it-works, trust banner, provider CTA |
| `search_desktop`, `search_mobile` | `/search` | `SearchComponent` | Keyword search, sidebar filters (desktop) & bottom sheet (mobile), 27 governorates, active chips, sort, pagination, empty/error states |
| `equipment_details_desktop`, `equipment_details_mobile` | `/equipment/:id` | `EquipmentDetailComponent` | Image gallery, availability & specialty badges, capabilities & applications, supervision & usage requirements, contact panel, related equipment |
| `training_details_desktop`, `training_details_mobile` | `/training/:id` | `TrainingDetailComponent` | Cover image, learning objectives, equipment covered, requirements, schedule & supervision, certificate note, contact panel, related trainings |
| `facility_profile_desktop`, `facility_profile_mobile` | `/facilities/:id` (+ `/facilities`) | `FacilityProfileComponent` (+ `FacilitiesListComponent`) | Cover, facility identity card, transparency notice, 4 tabs (Overview, Practical Training, Medical Equipment, Contact), sticky mobile CTA |

### Phase 2 — Future Provider Portal (22 Stitch Variants — Not Implemented in Phase 1)

- `provider_login_desktop/mobile`, `provider_register_desktop/mobile`, `forgot_password_desktop/mobile`, `reset_password_desktop/mobile`
- `dashboard_overview_desktop/mobile`, `facility_management_desktop/mobile`
- `equipment_management_desktop/mobile`, `add_equipment_desktop/mobile`, `edit_equipment_desktop/mobile`
- `training_management_desktop/mobile`, `add_training_desktop/mobile`, `edit_training_desktop/mobile`
- `account_settings_desktop/mobile`

### Phase 3 — Future Administration Portal (26 Stitch Variants — Not Implemented in Phase 1)

- `admin_login`, `admin_dashboard` (`_mobile`), `provider_management`, `admin_providers_mobile`, `provider_details`, `admin_provider_details_mobile`
- `admin_equipment` (`_mobile`), `admin_training` (`_mobile`), `specialties_categories`, `locations_management`
- `reports_support`, `admin_reports_mobile`, `homepage_content_cms`, `admin_users_permissions`, `admin_settings_permissions_mobile`, `admin_activity_log`, `platform_settings`
- `featured_placements` / `admin_featured_mobile` (NOTE: Paid featured placements are excluded under current no-monetization rules).
