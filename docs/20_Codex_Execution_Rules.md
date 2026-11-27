# Dwar --- Codex Execution Rules for All Remaining Work

Read all Dwar PRD/guideline/current-state documents before modifying
code.

## Never rebuild working functionality

Inspect the repository first. Preserve established patterns unless there
is a demonstrated defect.

## One phase at a time

For the requested phase: 1. inspect; 2. state relevant existing
implementation; 3. implement only that phase; 4. run migrations if
required; 5. build; 6. run tests; 7. manually verify where possible; 8.
report; 9. STOP.

## Never invent business requirements

If entity ownership, workflow, role behavior, statuses, notification
rules, or mobile behavior is undefined, ask for the missing requirement.

## Database

-   PostgreSQL.
-   UUID primary keys.
-   snake_case.
-   `is_active`.
-   audit fields.
-   indexed foreign keys.
-   soft deactivation.
-   EF Core migrations.
-   no direct database access across microservices.

## Backend

-   .NET 8.
-   feature/functionality-based modules.
-   OOP/SOLID.
-   interfaces + DI.
-   repository/service/controller.
-   DTOs only across API.
-   `ApiResponse<T>`.
-   async/cancellation.
-   server-side authorization.
-   search/pagination for lists.

## Frontend

-   React/Vite/TypeScript.
-   React Query for server state.
-   Zustand only for suitable client/global state.
-   central API client.
-   feature-specific typed API files.
-   no direct Axios in pages.
-   shared SearchableDropdown.
-   shared Toast.
-   shared ConfirmDialog.
-   permission-aware routes/actions.
-   no hardcoded dropdown values.

## Completion report

Always return: - phase status: PASSED/BLOCKED; - files created; - files
modified; - migrations; - API changes; - UI changes; - tests run and
exact results; - unresolved warnings; - manual verification steps; -
next planned phase.

Never say PASSED if validation was not actually run.
