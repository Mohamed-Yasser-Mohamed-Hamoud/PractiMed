# PractiMed REST API Endpoints (Phase 1)

**Base URL (Development):** `http://localhost:5206/api`  
**Swagger UI (Development):** `http://localhost:5206/swagger`

All endpoints return JSON (`camelCase`). Database entities are never exposed directly; all requests and responses use DTOs. No pricing, currency, fee, or payment fields exist in any endpoint.

---

## 1. Home Overview

- `GET /api/home`
  - Returns `HomeOverviewDto`: `specialties`, `featuredTrainings` (up to 3), `featuredEquipment` (up to 3), `totalFacilitiesCount`, `totalEquipmentCount`, `totalTrainingCount`.

## 2. Unified Search & Explore

- `GET /api/search`
  - Query parameters:
    - `q` (string, optional): keyword search across titles, descriptions, specialties, categories, facility names, governorates, and city areas.
    - `type` (`all` | `training` | `equipment`, default `all`).
    - `governorateId` (int, optional).
    - `specialtyId` (int, optional).
    - `categoryId` (int, optional — filters equipment).
    - `facilityTypeId` (int, optional).
    - `availableOnly` (bool, optional).
    - `supervisedOnly` (bool, optional).
    - `sort` (`training-first` | `equipment-first` | `name`, default `training-first`).
    - `page` (int, default `1`), `pageSize` (int, default `12`, max `50`).
  - Returns `PagedResultDto<SearchResultItemDto>`.

## 3. Facilities

- `GET /api/facilities`
  - Query parameters: `q`, `governorateId`, `facilityTypeId`, `specialtyId`, `page`, `pageSize`.
  - Returns `PagedResultDto<FacilitySummaryDto>`.
- `GET /api/facilities/{id}`
  - Returns `FacilityDetailDto` including contact info, images, available specialties, equipment list, and training opportunities list, or `404 Not Found` (`ApiErrorResponse`).

## 4. Medical Equipment

- `GET /api/equipment`
  - Query parameters: `q`, `governorateId`, `specialtyId`, `categoryId`, `facilityTypeId`, `availableOnly`, `supervisedOnly`, `sort`, `page`, `pageSize`.
  - Returns `PagedResultDto<EquipmentSummaryDto>`.
- `GET /api/equipment/{id}`
  - Returns `EquipmentDetailDto` including capabilities, applications, supervision info, usage requirements, contact info, images, and related equipment, or `404 Not Found`.

## 5. Practical Training

- `GET /api/training`
  - Query parameters: `q`, `governorateId`, `specialtyId`, `facilityTypeId`, `availableOnly`, `supervisedOnly`, `sort`, `page`, `pageSize`.
  - Returns `PagedResultDto<TrainingSummaryDto>`.
- `GET /api/training/{id}`
  - Returns `TrainingDetailDto` including learning objectives, equipment covered, supervision details, requirements, duration/schedule, certificate info, contact info, images, and related trainings, or `404 Not Found`.

## 6. Supporting Lookups

- `GET /api/governorates` — Returns all 27 Egyptian governorates sorted by `SortOrder`.
- `GET /api/specialties` — Returns all medical specialties with Material Symbols icon names.
- `GET /api/equipment-categories` — Returns equipment categories.
- `GET /api/facility-types` — Returns supported private facility types (`PrivateLab`, `PrivateHospital`).
