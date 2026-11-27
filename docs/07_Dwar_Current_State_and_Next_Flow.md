# Dwar --- Current State and Next Development Flow

## Current completed foundation

The current codebase already contains: - ASP.NET Core Identity and
MasterData APIs - PostgreSQL + EF Core - JWT authentication - YARP API
Gateway - React/Vite/TypeScript admin application - User, role and
permission administration - Departments - Lookup types and lookup
values - Generic searchable dropdown component - Toast, confirmation,
pagination and responsive admin layout

Do not rebuild these features.

## Governing rule

For every step: **Inspect -\> Design -\> Implement DB -\> Implement API
-\> Implement UI -\> Automated tests -\> Manual verification -\> Report
-\> STOP.**

Never start the next step until the current step passes.

## Next sequence

1.  Phase 3A --- Foundation hardening
2.  Phase 3B --- Security and authorization hardening
3.  Phase 3C --- Dynamic dropdown completion
4.  Phase 3D --- Automated test baseline
5.  Phase 4A --- Organization/Tenant foundation
6.  Phase 4B --- Site/Property foundation
7.  Phase 4C --- Membership and scoped access
8.  Phase 4D --- Dashboard/navigation foundation
9.  Phase 5 --- First real business module (must be defined/approved
    before implementation)
10. Phase 6 --- Android foundation
11. Phase 7 --- iOS foundation
12. Phase 8 --- Notifications, reporting, observability and production
    readiness

Do not invent Phase 5 business requirements. Ask for the module
specification before creating its schema or workflow.
