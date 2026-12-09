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

## 7. Student Accounts

Student accounts use email and password only: there is no verification-code step by design.
The role is decided by the server, and the student endpoints refuse a provider account just as the
provider endpoints refuse a student account.

- `GET /api/student/auth/csrf` — Issues the antiforgery token (`X-CSRF-TOKEN`) for student writes.
- `POST /api/student/auth/register` — Body: `fullName`, `email`, `phoneNumber`, `university`, `academicYear` (1-7), `password`, `confirmPassword`. Creates the account and its `StudentProfiles` row, signs it in, returns `StudentMeDto`. `409` for an email already in use, `400` for validation.
- `POST /api/student/auth/login` — Body: `email`, `password`. Returns `StudentMeDto`, or `401` with the same message for a wrong password, an unknown email, a deactivated account and a provider account.
- `POST /api/student/auth/logout` — `204`, ends the session.
- `GET /api/student/auth/me` — `StudentMeDto`: `userId`, `fullName`, `email`, `phoneNumber`, `university`, `academicYear`, `averageRating`, `reviewCount`, `reviews`.
- `GET /api/students?q=&page=&pageSize=` — Signed in only. `PagedResultDto<StudentListItemDto>` for the facility's student picker; no contact details.
- `GET /api/students/{id}` — Signed in only. `StudentProfileDto`: name, university, academic year, average rating and the comments received. Email and mobile are never part of it.
- `GET /api/auth/me` — `SessionMeDto` (`signedIn`, `user`), `200` for a signed-out visitor too, so a public page can decide whether to show a comment form.

## 8. Comments and Ratings

Any signed-in account may comment on any student profile or any facility profile, and may comment
more than once. Only the author can change or remove a comment; anyone else gets `404`, the same
answer an unknown id gets.

- `GET /api/facilities/{id}/reviews` — Public. `ProfileReviewsDto`: `averageRating`, `reviewCount`, `reviews`. `404` for an unknown facility.
- `GET /api/students/{id}/reviews` — Signed in. `ProfileReviewsDto`.
- `GET /api/reviews/mine` — Signed in. The comments this account wrote, each with `canEdit: true`.
- `POST /api/reviews` — Body: `targetType` (`Student` or `Facility`), `targetId`, `rating` (1-5, optional), `note` (2-1000 characters). Returns `201` with the `ReviewDto`; `404` when the target profile does not exist.
- `PUT /api/reviews/{id}` — Body: `rating`, `note`. Author only.
- `DELETE /api/reviews/{id}` — Author only. `204`.
