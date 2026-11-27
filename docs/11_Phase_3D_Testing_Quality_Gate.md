# Dwar --- Phase 3D: Automated Testing and Quality Gate

## Objective

Create a reliable regression baseline before introducing new business
domains.

## Backend tests

Create/complete xUnit tests for: - authentication; - JWT/claims; - user
service; - role/permission assignment; - dynamic authorization; -
Department CRUD/search/pagination; - Lookup Type CRUD/search; - Lookup
Value CRUD/search; - generic dropdown resolution; - active-only dropdown
behavior; - soft deactivation; - invalid pagination; - 401/403 behavior.

Prefer integration tests for API + EF behavior where valuable.

## Frontend tests

Using the existing test stack, cover: - Login flow; - ProtectedRoute; -
permission-based route/action visibility; - SearchableDropdown
debounce; - SearchableDropdown pagination; - single/multiple
selection; - API error state; - confirmation dialog; - toast behavior; -
Department list search/pagination.

## Quality commands

Run all applicable: - `dotnet restore` - `dotnet build` -
`dotnet test` - `npm run lint` - `npm run test` - `npm run build`

## Rule

Do not mark the phase passed if tests were not actually executed. Report
environment limitations explicitly.

## Definition of Done

Core Identity + MasterData functionality has automated regression
coverage and all builds/tests pass.

STOP.
