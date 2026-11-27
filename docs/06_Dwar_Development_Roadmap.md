# Dwar — Development Roadmap (Step-by-Step, Incremental)

> Rule for every phase below: **build → test → confirm it works correctly → only then start the next phase.** Never start two phases in parallel while the app is still small.

---

## Phase 0 — Project Scaffolding
**Build:**
- Empty solution structure: `Dwar.Identity.Api`, `Dwar.MasterData.Api`, `Dwar.Gateway`.
- Empty React project (`Vite` + TypeScript) with the folder skeleton from `04_Dwar_Frontend_Guidelines.md`.
- PostgreSQL server reachable (dummy connection strings from `02_Dwar_Database_Guidelines.md`, replace with real when available).
- Git repo(s), basic CI stub (build + test on push) — optional but recommended even at this stage.

**Definition of Done:** each project runs locally and returns a health-check `200 OK`; React app renders a blank shell.

---

## Phase 1 — Auth Foundation
**Build:**
- DB: `users`, `roles`, `permissions`, `role_permissions`, `user_roles` tables (with mandatory columns).
- Backend (`Dwar.Identity.Api`): register → login → JWT issuance → `GET /api/users/me`.
- Frontend: `LoginPage`, auth store (Zustand), protected route wrapper.
- Gateway: route `/api/identity/*` → Identity service.

**Test:** register a user, log in, receive JWT, call a protected endpoint successfully, confirm unauthorized calls are rejected.

**Definition of Done:** a real admin user can log into the (mostly empty) admin panel.

---

## Phase 2 — Generic Dropdown Framework (critical foundation — build before other business features)
**Build:**
- DB: `lookup_types`, `lookup_values` tables + `pg_trgm` extension + one real dropdown-source table (`departments`) as a proof case.
- Backend (`Dwar.MasterData.Api`): `IDropdownProvider` interface, `LookupDropdownProvider`, `DepartmentDropdownProvider`, keyed DI registry, single `DropdownsController` (`GET /api/dropdowns/{key}`).
- Frontend: the one reusable `SearchableDropdown` component consuming that endpoint.
- Admin screens: `LookupTypeListPage`, `LookupValueListPage`, `DepartmentListPage`/`DepartmentFormPage` to manage the source data.

**Test:**
- Create a new lookup type + values entirely through the admin panel (no code change) and confirm it's immediately selectable via `SearchableDropdown` using its key.
- Confirm search/pagination work and only `is_active = true` items are returned.

**Definition of Done:** the dropdown pattern is proven end-to-end and reusable — this unblocks every future feature that needs a dropdown, on web *and* eventually mobile.

---

## Phase 3 — User & Role Management (Admin Panel)
**Build:**
- Admin screens: `UserListPage`, `UserFormPage` (role assignment using the dropdown component), `RoleListPage`, `PermissionListPage`.
- Backend: CRUD endpoints for users/roles/permissions, all permission-checked.

**Test:** create a user, assign a role, confirm permission-based UI/endpoint restrictions work correctly.

**Definition of Done:** full admin/user/role lifecycle works and is protected by real permissions (not hardcoded checks).

---

## Phase 4 — First Real Business Module (to be defined with stakeholder)
**Build:** one concrete business domain (e.g., Orders, Inventory, Bookings — to be decided), following the exact same pattern: DB tables (with `is_active` + audit columns) → dedicated microservice or module → dropdown-eligible master tables registered into the dropdown registry → admin panel screens named after the functionality.

**Test:** full CRUD + workflow test of this module in isolation.

**Definition of Done:** stakeholder sign-off that this module behaves as intended in a near-production-like environment.

---

## Phase 5 — Mobile App: Auth + Dropdown Parity
**Build:**
- Android: `LoginScreen` + `SearchableDropdown` composable wired to the same `/api/dropdowns/{key}` endpoint.
- iOS: `LoginView` + `SearchableDropdownView` wired the same way.

**Test:** log in from both native apps, populate at least one screen using a DB-driven dropdown (e.g. Departments), confirm results match the web admin panel exactly.

**Definition of Done:** mobile apps prove the same "no hardcoded lists" architecture holds cross-platform.

---

## Phase 6 — First Real Business Module on Mobile
**Build:** the same business module from Phase 4, now surfaced in the mobile apps (or a mobile-appropriate subset of it), reusing the same APIs.

**Test:** parity test — same data, same rules, different UI.

---

## Phase 7+ — Additional Business Modules, Notifications, Reporting
Each added one at a time, following the identical pattern established in Phases 1–2:
1. DB tables (`is_active` + audit columns, dropdown-source tables registered).
2. Backend module (functionality-based folder, OOP services/repositories).
3. Frontend feature folder + pages (functionality-named).
4. Mobile screens reusing the same repository/dropdown pattern.
5. Test before moving to the next module.

---

## Governing Rule Throughout
No phase begins until the previous one is:
1. Fully built,
2. Fully tested (automated where practical + manual functional check),
3. Confirmed acceptable by whoever is validating the product.

This keeps Dwar's scope always small, always working, and always consistent with the architecture defined in the companion guideline documents.
