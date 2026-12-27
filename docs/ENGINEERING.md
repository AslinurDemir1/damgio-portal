# Damgio Portal — Engineering Handbook

> Single source of truth for this repo. Read before writing code.
> Every work session ends with a dated entry in §7 (work log).
> Product text is Turkish; code, commits, identifiers are English.

| Field | Value |
|---|---|
| Course | BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları (2026–2027 Güz) |
| Group | Damgio — Aslınur Demir (lead W1–5), Zehra Vural (lead W6–9) |
| Repo | `github.com/AslinurDemir1/damgio-portal` (public) |
| Sister repo | `github.com/zehravural1/damgio-ios` (BLM4587, SwiftUI) |
| Predecessor | `TapKart` (Flutter + Firebase, private) — domain reference only |

---

## 1. Product

App-less NFC/QR stamp card for cafes. The customer taps the table NFC / scans QR,
opens their card in the browser; staff (or the counter NFC "tokmak") adds a stamp.
After `RequiredStamps` (e.g. 7+1) a reward is earned.

| Actor | Surface |
|---|---|
| Customer | Mobile web (`/s/{slug}`), later iOS app |
| Admin (shop owner) | Admin panel (`/Admin`) |
| Cashier | Desk screen (`/Desk`) — stamp + redeem only |
| iOS app | REST API `/api/v1` with JWT |

## 2. Locked decisions

| ID | Decision |
|---|---|
| D01 | ASP.NET Core **MVC** on **.NET 10 (LTS)** — matches course material. |
| D02 | **PostgreSQL** via **EF Core (Npgsql)**; schema only via migrations. |
| D03 | One backend for web **and** iOS. iOS consumes `/api/v1` (OpenAPI contract in `contracts/`). |
| D04 | Layers: `Damgio.Core` (domain, rules) ← `Damgio.Infrastructure` (EF, Identity) ← `Damgio.Web` (MVC + API). Core references nothing. |
| D05 | Auth: ASP.NET Core Identity. Cookie for MVC, JWT bearer for API. |
| D06 | Roles: `Admin`, `Cashier`, `Customer`. |
| D07 | Stamps are written **only server-side** inside a transaction with a cooldown (default 180 s). |
| D08 | Reward cycle: `CurrentStamps >= RequiredStamps` → `RewardEarned` event, `CurrentStamps = 0`, `LifetimeStamps` keeps counting. |
| D09 | NFC tokmak = NTAG URL `/s/{slug}/tap?k=…`; only the SHA-256 hash of `k` is stored. |
| D10 | No secrets in git. Connection strings via `dotnet user-secrets` or environment variables. |
| D11 | Git: feature branch → PR → review by the other member → **merge commit** (no squash; authorship is graded). |
| D12 | Conventional commits: `feat:`, `fix:`, `docs:`, `chore:`, `test:`, `refactor:`. |

## 3. Open decisions

| ID | Question | Default |
|---|---|---|
| O01 | Customer login on web | Identity account (phone + password) |
| O02 | Organizations / chains (one card across branches) | After the course |
| O03 | Hosting for production | After the course |

## 4. Data model

```
AspNetUsers (AppUser) 1─N StampCards
                      1─N ShopMembers
Shops     1─N Programs
          1─N ShopMembers
          1─N Devices
Programs  1─N StampCards
StampCards 1─N StampEvents
```

| Table | Key columns |
|---|---|
| `Shops` | Name, Slug (unique), Address, IsActive |
| `Programs` | ShopId, Name, RequiredStamps, RewardName, StampCooldownSeconds |
| `StampCards` | UserId, ProgramId, CurrentStamps, LifetimeStamps, LastStampAt (unique UserId+ProgramId) |
| `StampEvents` | StampCardId, Type (Stamp / RewardEarned / RewardUsed), Source (Tap / Manual), ActorUserId, CreatedAt |
| `ShopMembers` | ShopId, UserId, Role (Owner / Cashier) (unique ShopId+UserId) |
| `Devices` | ShopId, Name, KeyHash, IsActive |

Reserved slugs: `admin`, `api`, `desk`, `s`, `account`, `login`, `swagger`.

## 5. API (v1)

| Method | Route | Who |
|---|---|---|
| POST | `/api/v1/auth/token` | anyone (JWT for iOS) |
| GET | `/api/v1/auth/me` | any signed-in user |
| GET/POST/PUT/DELETE | `/api/v1/stampcards` | Admin (course: full CRUD + Swagger) |
| GET | `/api/v1/me/cards` | Customer |
| GET | `/api/v1/me/cards/{cardId}/events` | Customer (own card only) |
| POST | `/api/v1/tap` | Customer |
| GET | `/api/v1/desk/shops` | Cashier, Admin |
| GET | `/api/v1/desk/shops/{shopId}/cards?query=` | Cashier (member of shop), Admin |
| POST | `/api/v1/desk/shops/{shopId}/cards/{cardId}/stamp` | Cashier (member of shop), Admin |
| POST | `/api/v1/desk/shops/{shopId}/cards/{cardId}/redeem` | Cashier (member of shop), Admin |
| GET | `/api/v1/desk/shops/{shopId}/cards/{cardId}/events` | Cashier (member of shop), Admin |

Auth (D05): `[ApiAuthorize]` uses the `DamgioApi` policy scheme — `Authorization: Bearer` → JWT, otherwise the
Identity cookie. JWT claims: `sub`, `email`, `name`, `role` (one per role),
`ssh` (SHA-256 of the security stamp; checked on every request, so locking a user or changing roles revokes tokens). Signing key `Jwt:SigningKey`
from user-secrets / env (D10). 401/403 on `/api` return `ApiErrorResponse` JSON, never a login redirect.
All `[ApiController]` validation failures return `VALIDATION` with per-field `details`.

Desk rules (W6): cashier acts only in shops where they are a `ShopMember` (Admin everywhere); nobody stamps
or redeems on their own card; manual stamps obey the cooldown (D07); stamp/redeem lock the card row
(`SELECT … FOR UPDATE`) inside the transaction. Rules live in `Damgio.Core/Rules/StampRules.cs` and
`Damgio.Web/Services/DeskService.cs` (shared by `/Desk` and `/api/v1/desk`).

Error codes: `UNAUTHENTICATED`, `PERMISSION_DENIED`, `NOT_FOUND`, `SHOP_INACTIVE`,
`INVALID_DEVICE`, `COOLDOWN`, `SLUG_TAKEN`, `ALREADY_USED`, `RATE_LIMITED`, `VALIDATION`, `ALREADY_EXISTS`,
`METHOD_NOT_ALLOWED`, `CONFLICT`, `INTERNAL`.

Error handling (W8, `Services/ErrorHandlingExtensions.cs` + `Services/ErrorMessages.cs`): every `/api` error has an
`ApiErrorResponse` body — unhandled exceptions → `INTERNAL` 500 (no exception details, only a trace id), empty
404/405/415 → `NOT_FOUND` / `METHOD_NOT_ALLOWED` / `VALIDATION`. MVC pages: 4xx → Turkish page at `/hata/{code}`,
unhandled exceptions → `/Home/Error` (outside Development). Identity errors are Turkish (`TurkishIdentityErrorDescriber`).
(`RATE_LIMITED` is also returned by `auth/token` when Identity lockout is active.)

## 6. Course requirements checklist

- [x] ASP.NET Core MVC
- [x] PostgreSQL + EF Core + migrations
- [x] ≥ 4–5 tables, ≥ 1 one-to-many
- [x] Web API full CRUD + Swagger (W3)
- [x] Form validation (W2)
- [x] Login + ≥ 2 roles (W1–W2, Zehra)
- [x] Admin panel (W2–W7: Shops, Programs, ShopMembers, Devices, Metrics & Reports, Users & Roles, Period Summary)
- [x] Mobile-friendly UI (W4, W8)
- [x] End-to-end tests (W8)
- [x] README with setup + migration steps
- [x] No secrets in repo

## 7. Work log

Newest first.

### 2026-12-27 — Gap review after Week 9: migration, first-tap race, login lockout, packages, mobile

- Migration: `AddStampEventsCreatedAtTypeIndex` had no `[DbContext]` attribute, so EF Core ignored it and the index was never created. Added the designer file; run `dotnet ef database update` once on existing databases. `MigrationTests` fails if a migration class is not discovered or the model has unmigrated changes.
- First tap: concurrent first `POST /api/v1/tap` requests hit the unique index and returned 500. Card opening + row lock now live in `Services/StampCardStore.cs`, shared by the API tap, the web tap and the card page.
- Web login counts failed attempts (5 → lockout), like `auth/token`; before, only the API did.
- Packages: ASP.NET Core / EF Core 10.0.13 → 10.0.16, `Microsoft.Bcl.Cryptography` pinned to 10.0.16 (GHSA-47j5-f64q-w7xc, GHSA-jhxf-6qff-p2jg). Build has 0 warnings; `.editorconfig` matches the code style in use.
- Mobile (375 px emulation, not a physical phone): `/Admin` no longer scrolls sideways; form fields are 44 px high with 16 px text (iOS Safari zooms on smaller text).
- Performance: admin pages run a constant number of SQL queries regardless of shop count (no N+1); the card page loads only the last 5 events.
- Tests: `MigrationTests.cs`, three new cases in `SecurityEndToEndTests.cs`.

### 2026-12-27 — Week 9: security review

- JWT revocation: tokens carry `ssh`; `OnTokenValidated` compares it with the user's current security stamp. Locked, deleted or re-roled users get 401 at once instead of after token expiry (120 min). Tokens issued before this change are rejected; clients sign in again.
- Web tap: `/s/{slug}/tap` now uses `StampRules` in a transaction with a row lock, like the API and the desk; first-card creation uses `ON CONFLICT DO NOTHING`.
- Authorization sweep: no unprotected admin or API action found; `Week9Tests` fails when a new action has no `[Authorize]` and is not on the public list.
- Tests: `Week9Tests.cs`, `EndToEnd/SecurityEndToEndTests.cs`.

### 2026-12-19 — Week 8 (Aslınur part): mobile, performance and tap cleanup

- Mobile: navigation now collapses at the medium breakpoint; the obsolete Week 4 navigation badge is removed. Phone-width controls have 44 px touch targets, tables retain horizontal scroll inside their responsive containers, and account forms provide email/phone/password autocomplete and mobile keyboard hints.
- Performance: read-only Programs, Shops and customer-card API queries use `AsNoTracking()`. Admin event filtering has an index on `(CreatedAt, Type)`; response compression and one-week static-file cache headers are enabled.
- Consistency: `POST /api/v1/tap` now locks the card row in a transaction and delegates cooldown/reward-cycle decisions to `StampRules`, matching the cashier desk flow.

### 2026-12-13 — Week 8 (Zehra part): end-to-end tests, error messages

- End-to-end tests: `tests/Damgio.Tests/EndToEnd/` — `WebApplicationFactory<Program>` runs the whole app against a
  throw-away PostgreSQL database (`damgio_e2e_<guid>`, migrated + seeded, dropped afterwards). Server from
  `DAMGIO_E2E_CONNECTION` or `ConnectionStrings__Default` (CI); skipped when neither is set.
  - API: tap → desk search → stamp → reward (D08) → redeem → customer cards + history; cooldown on tap and desk (D07);
    authorization (no token, wrong role, other shop's cashier, other customer's card, wrong NFC key); error bodies.
  - Web: real login form with antiforgery, role-based redirects, customer card / history / tap, every admin page and CSV,
    cashier desk, Turkish 404 / error pages, Turkish login and register errors.
- Error messages: `UseDamgioErrorHandling()` (see §5); Turkish `Error.cshtml` for all status codes; login says when the
  account is locked; `/s/{unknown}` now returns 404 (was 200).
- Package: `Microsoft.AspNetCore.Mvc.Testing` (tests only).
- Tests: `Week8Tests.cs` (error texts, API error mapping, Turkish Identity errors) + the end-to-end suite.
- **Left for Aslınur (W8):** mobile browser compatibility, performance and code cleanup — see `docs/tasks/Hafta08.md`.

### 2026-12-06 — Week 7: Admin user & role management, period summary report (Zehra)

- User management: `UsersController` (`/Users`, Admin only) — search by name/e-mail/phone (LIKE-escaped, 2–100 chars), role filter, paging (20), role counters and locked-account count; `/Users/Details/{id}` with cards, shop memberships and the user's last staff actions.
- Roles: checkbox editor (`UpdateRoles`) with rules in `Services/UserAdminRules.cs` — at least one role, an admin cannot drop their own Admin role, the last Admin keeps the role. Security stamp is refreshed on role change and lock; `SecurityStampValidatorOptions.ValidationInterval` lowered to 1 min so open cookie sessions pick it up.
- Lock / unlock: lockout end set 100 years ahead; blocks web login and `POST /api/v1/auth/token`. Self-lock and locking the last active Admin are refused.
- Period summary: `/Admin/Summary` compares the last 7/30/90 days with the previous equal period (stamps, rewards earned/used, active customers, new cards), program performance table (active cards, average stamps per card, cards one stamp from reward), weekday distribution, card progress buckets, top 10 customers; `/Admin/ExportSummaryCsv`. Calculations in `Services/AdminSummaryCalculator.cs`.
- Navigation: "Özet" and "Kullanıcılar" in the navbar, two new cards on `/Admin`.
- Tests: `Week7Tests.cs`.
- **Next:** Aslınur's security review (authorization sweep incl. `/Users`, effect of lockout on already-issued JWTs); W8 mobile UI polish and iOS cashier screen on `/api/v1/desk`.

### 2026-12-04 — Week 6: JWT API auth, cashier constraints, StampEvents history, validation hardening (Zehra)

- JWT (D05): `Microsoft.AspNetCore.Authentication.JwtBearer`; `DamgioApi` policy scheme (Bearer → JWT, else cookie); `AuthController` with `POST /api/v1/auth/token` (lockout-aware) and `GET /api/v1/auth/me`; signing key from user-secrets/env (D10); Swagger Bearer "Authorize"; JSON 401/403 for `/api`.
- Security fix: `StampCardsController` had no `[Authorize]` — now `[ApiAuthorize(Roles = Admin)]`.
- Cashier constraints: `DeskService` shared by `/Desk` and new `/api/v1/desk/...`; shop-membership check, no self-stamp/self-redeem, cooldown on manual stamps (D07), row lock against double submit. Shop owners added as members also get the `Cashier` role.
- Domain: `StampRules` (cooldown, reward cycle, reward balance) in `Damgio.Core/Rules`.
- StampEvents history: `/Desk/History/{id}` (filter + paging, staff/device names), `/s/{slug}/history` for the customer, `GET /api/v1/me/cards/{id}/events`, desk events endpoint; `StampEventDto` gains `typeLabel`, `sourceLabel`, `deviceName`, filled `actorUserName`.
- Validation hardening: uniform `VALIDATION` error body with field details for all API endpoints; length/range limits on login, register, shop member, program, tap and create-card requests; LIKE wildcards escaped in desk search.
- Contract: `contracts/openapi-v1.json` — fixed broken `$ref` keys, added auth, history and desk endpoints and the Bearer scheme.
- Tests: `Week6Tests.cs` (stamp rules, JWT issue/validate/expiry, validation, desk search helpers, history paging).
- **Next:** W7 — admin panel completion, report/summary screens, security review (plan: Zehra panels, Aslınur security); iOS login + customer cards on the new API.

### 2026-12-04 — Week 5: Admin Metrics/Reporting, NFC Device Management & Desk Security (Aslınur)

- NFC Device Management: `DevicesController` (`/Devices`) implemented for Admin to list, create, toggle active status, delete, and rotate SHA-256 keys (`RotatedAt`) for NFC tokmak devices; one-time NTAG URL (`/s/{slug}/tap?k=...`) shown upon creation/rotation (D09) and integrated into `Shops/Details`.
- Admin Metrics & Reporting: `AdminController` (`/Admin` and `/Admin/Reports`) enhanced with live KPI cards, shop-by-shop performance metrics, NFC vs Manual stamp distribution, daily activity breakdown, recent audit events, and UTF-8 BOM CSV export (`/Admin/ExportReportsCsv`) via `AdminMetricsCalculator`.
- Cashier Desk Hardening: Added `ShopMembers` authorization checks (`CanAccessShopAsync`), active shop/program guards, and database transactions (D07) to `DeskController.AddStamp` and `DeskController.RedeemReward`, plus customer `FullName` search in `/Desk`.
- Navigation & Documentation: Updated `_Layout.cshtml`, `Home/Index.cshtml`, `docs/tasks/Hafta05.md`, and `docs/videos/Hafta05.md`.
- **Left for Zehra (W5 & W6 Handover):** `POST /api/v1/auth/token` JWT Bearer authentication for `damgio-ios` (D05), Week 5 PR review & merge (D11), and taking over project leadership for W6–9.

### 2026-11-09 — Week 4 completion: Mobile-friendly Customer Card (/s/{slug}), NFC/QR Tap Flow & API (Aslınur & Zehra)

- Customer Card Surface: `CustomerCardController` (`/s/{slug}`) implemented with responsive mobile layout, styled using shared design tokens (`design/tokens.json`).
- Auto-enrollment: Automatically creates a digital stamp card for authenticated customers visiting the shop's URL.
- NFC Tap Flow: `/s/{slug}/tap?k=...` endpoint handles counter device taps, SHA-256 key hash verification (D09), cooldown checking (D07) and D08 reward cycle resets.
- Web API Endpoints: `CustomerController` (`/api/v1/me/cards` and `/api/v1/tap`) for iOS client (`damgio-ios`) and mobile apps.
- OpenAPI Contract: Updated `contracts/openapi-v1.json` with customer card summary and tap endpoints.
- UI & Interaction: Real-time cooldown countdown timer in JS, animated stamp grid, celebration notice upon reward earn, and demo tap simulator.
- Seed Data: Demo shop ("Kadıköy Damgio Cafe"), program ("7 Kahveye 1 İkram"), NFC device, demo customer and cashier accounts added to `DbSeeder.cs`.
- Unit Tests: 79 unit tests passing (`dotnet test`), verifying SHA-256 hashing, tap logic, cooldown enforcement, and auto-enrollment.
- Documentation: `docs/tasks/Hafta04.md` and `docs/videos/Hafta04.md` completed.
- **Next:** W5 — Cashier Desk screen (`/Desk`), manual stamp & reward redemption, and metrics reporting.

### 2026-11-06 — Week 3 completion: StampCards Web API (Full CRUD + Swagger) & ShopMembers (Aslınur & Zehra)

- Web API: `StampCardsController` (`/api/v1/stampcards`) implemented with complete RESTful CRUD operations (GET all with filters, GET by id with event history, POST create, PUT update with reward cycle D08, DELETE).
- OpenAPI / Swagger: Swashbuckle OpenAPI v1 configured with XML documentation comments, available at `/swagger`.
- Contract: Generated and published `contracts/openapi-v1.json` for the iOS application (`zehravural1/damgio-ios`).
- ShopMembers: Staff/Cashier management integrated into Admin Shop Details (`/Shops/Details/{id}`); support for adding and removing shop members with role assignments (`Cashier`, `Owner`) and uniqueness validation.
- Unit Tests: 59 unit tests passing (`dotnet test`), verifying DTO validations, reward cycle resets, cooldown logic, and member constraints.
- Admin UI & Layout: Direct shortcuts to Swagger UI and raw API endpoints added to Admin Dashboard and main navigation.
- Documentation: `docs/tasks/Hafta03.md` and `docs/videos/Hafta03.md` created.
- **Next:** W4 — Customer card display screen (`/s/{slug}`), mobile-friendly UI and NFC tap flow.

### 2026-10-31 — Week 2 completion: Admin CRUD for Shops and Programs (Aslınur & Zehra)

- MVC Controllers: `ShopsController` and `ProgramsController` implemented with full CRUD operations (`Index`, `Create`, `Edit`, `Details`, `Delete`).
- Form Validation: Client-side (jQuery Unobtrusive) and server-side (`ModelState.IsValid`) validation with localized Turkish messages across all forms.
- URL Slug: Automatic slug generation, reserved route validation (`admin`, `api`, `login`, etc.) and database uniqueness checks.
- Admin UI: Razor views created for Shops and Programs management; Admin Dashboard (`/Admin`) enhanced with shortcut cards.
- Layout: Cleaned and integrated navigation bar with role-based visibility (`Roles.Admin`).
- Verification: All Week 2 checklist items completed and verified.
- **Next:** W3 — StampCards Web API (full CRUD with Swagger) + ShopMembers.

### 2026-10-22 — Week 1 skeleton (Aslınur)

- Solution: `Damgio.Core`, `Damgio.Infrastructure`, `Damgio.Web`, `Damgio.Tests` on .NET 10.
- Domain entities + `AppDbContext` (Identity tables included) + `InitialCreate` migration on PostgreSQL.
- README, CI (build + test), PR/issue templates, video script `docs/videos/Hafta01.md`.
- **Left for Zehra (W1):** role seeding (Admin/Cashier/Customer), login/register/logout UI — see `docs/tasks/Hafta01.md`.
- **Next:** W2 — Shop/Program CRUD in Admin area with validation.
