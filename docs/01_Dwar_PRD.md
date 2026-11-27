# Dwar — Product Requirements Document (PRD)

## 1. Project Summary
**Dwar** is a multi-platform system consisting of:
- A **web Admin Panel** (React) for managing all master/configuration data and business operations.
- **Mobile apps** for end users — native Android (Kotlin) and native iOS (Swift).
- A **PostgreSQL**-backed **.NET microservices** backend serving both the admin panel and mobile apps through shared, versioned REST APIs.

The system is designed to be **data-driven**: business rules, dropdown/lookup values, and configuration live in the database, not hardcoded in any client. It is built **incrementally** — one functional vertical slice at a time, each fully tested before the next begins.

---

## 2. Goals & Objectives
1. Build a scalable, maintainable platform that can grow to **millions of users** without architectural rewrites.
2. Keep all configurable business data (dropdowns, statuses, categories, roles, permissions, etc.) in the **database**, exposed via a **single reusable API pattern**, never hardcoded in frontend or mobile code.
3. Maintain strict **separation of concerns** using OOP principles in the backend and a **functionality-based folder structure** in every codebase (backend, frontend, Android, iOS) — never generic/random file names.
4. Deliver the product **incrementally**: build one feature end-to-end (DB → API → UI) → test → get sign-off → move to the next.
5. Establish one **reusable, searchable, paginated dropdown component + API contract** used everywhere in the app instead of one-off implementations.

---

## 3. Tech Stack

| Layer | Technology |
|---|---|
| Database | PostgreSQL |
| Backend | .NET 8 (ASP.NET Core Web API), Microservices architecture, EF Core (Npgsql) |
| Admin Panel (Web) | React (Vite + TypeScript), React Query, Zustand |
| Android App | Kotlin, Jetpack Compose, MVVM |
| iOS App | Swift, SwiftUI, MVVM |
| API Gateway | YARP (Reverse Proxy) or Ocelot |
| Auth | JWT (issued by an Identity microservice), role/permission data driven from DB |

---

## 4. Core Design Principles (apply to every module built)
1. **Database-driven configuration** — any list of values shown in a dropdown, filter, or select control must come from a database table, never be hardcoded in any client (web, Android, iOS).
2. **One generic dropdown mechanism** — a single backend contract (`GET /api/dropdowns/{key}?search=&page=&pageSize=`) and a single reusable frontend/mobile component serve **every** dropdown in the system. Adding a new dropdown means adding a table + registering a provider — never writing a new endpoint or new UI component.
3. **`is_active` everywhere** — every table in the database includes an `is_active` boolean column (see `02_Dwar_Database_Guidelines.md`). Nothing is hard-deleted; it is deactivated.
4. **OOP + SOLID in backend** — interfaces, dependency injection, single-responsibility services/repositories. No static/procedural god-classes.
5. **Functionality-based structure everywhere** — folders and file names describe *what business feature* they belong to (`Users`, `Dropdowns`, `Orders`, `Departments`), never `Page1`, `Component2`, `Helper`, `Misc`.
6. **Incremental delivery** — nothing is built "all at once." Each module is: designed → built → tested end-to-end → reviewed → then the next module starts.

---

## 5. Primary Users / Personas
- **Super Admin / Admin** — manages master data (the source of all dropdowns), users, roles/permissions, and business configuration through the Admin Panel.
- **Operational Staff (Admin Panel users)** — day-to-day users of the admin panel scoped by role/permission.
- **End User (Mobile)** — consumes the Android/iOS app; scope of features TBD per business module.

---

## 6. Functional Modules (high-level, to be built incrementally — see Roadmap doc)
1. **Identity & Access** — Login, JWT issuance/refresh, Users, Roles, Permissions (all DB-driven).
2. **Master Data / Dropdown Management** — generic Lookup Types/Values admin screens + dedicated master entity screens (e.g., Departments, Categories, Countries), all exposed through the generic dropdown API.
3. **Admin Panel Business Modules** — defined per business domain as the project grows (added one at a time, after module 1 & 2 are stable).
4. **Mobile App** — Auth + core business features consuming the same APIs as the admin panel, using the same DB-driven dropdown pattern natively.
5. **Notifications / Reporting** — later phase, out of scope for the initial build.

---

## 7. Non-Functional Requirements
- **Scalability**: stateless services behind a gateway/load balancer; pagination and search on every list/dropdown endpoint (never return unbounded result sets); designed to scale horizontally per microservice.
- **Performance**: dropdown/search endpoints must be indexed (see DB guidelines) and support debounced, paginated search rather than loading full tables into the client.
- **Security**: JWT-based auth, role/permission checks enforced server-side (not just hidden in UI), parameterized queries only (EF Core), secrets never hardcoded — connection strings via configuration/secret store.
- **Maintainability**: consistent naming, consistent folder structure, consistent API response envelope, across every service and client.
- **Auditability**: every table carries `created_at`, `created_by`, `updated_at`, `updated_by`, `is_active`.

---

## 8. Development Approach
This project is built **incrementally**, not as one large release:

1. Define one thin vertical slice (DB table(s) → backend service/endpoint → frontend or mobile screen).
2. Build it fully.
3. Test it (unit + manual functional test).
4. Confirm with stakeholder it behaves correctly.
5. Only then move to the next slice.

See `06_Dwar_Development_Roadmap.md` for the concrete phase-by-phase plan, starting with the **Auth module** and the **Generic Dropdown framework** — because almost every later module depends on both.

---

## 9. Out of Scope (Phase 1)
- Real-time features (chat, push notifications) — later phase.
- Multi-language / i18n — later phase, though DB text fields should be designed to not block it later.
- Advanced analytics/reporting dashboards — later phase.

---

## 10. Open Items / Assumptions
- **Database connection strings**: not yet provided. Guideline docs use clearly-marked dummy placeholders (e.g. `Host=localhost;Port=5432;Database=dwar_identity_db;...`). Replace with real values before running migrations, or share them and they'll be filled in.
- Exact list of business modules beyond Identity and Master Data will be defined module-by-module as development proceeds, per the incremental approach.
- Design system reference (colors/typography) not yet defined — `04_Dwar_Frontend_Guidelines.md` proposes a token-based system that can be swapped for a specific brand kit later.

---

## 11. Companion Documents
| File | Purpose |
|---|---|
| `02_Dwar_Database_Guidelines.md` | AI/dev instructions for schema design, naming, mandatory columns, dropdown data model |
| `03_Dwar_Backend_Guidelines.md` | AI/dev instructions for .NET microservices structure, OOP patterns, generic dropdown API |
| `04_Dwar_Frontend_Guidelines.md` | AI/dev instructions for React admin panel structure, reusable searchable dropdown component |
| `05_Dwar_Mobile_Guidelines.md` | AI/dev instructions for Kotlin (Android) & Swift (iOS) structure and dropdown pattern |
| `06_Dwar_Development_Roadmap.md` | Phase-by-phase incremental build plan with definition-of-done per phase |
