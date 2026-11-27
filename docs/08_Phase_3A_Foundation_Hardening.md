# Dwar --- Phase 3A: Foundation Hardening

## Objective

Close known gaps in the existing MasterData and frontend implementation
without changing established architecture.

## Tasks

### 1. Server-side MasterData search

Implement real server-side `search` support for: - Departments - Lookup
Types - Lookup Values

Requirements: - Search in repository/query layer, not client-side. -
Case-insensitive search. - Keep `page` and `pageSize`. - Never load the
full table and filter in memory. - Add/verify appropriate PostgreSQL
indexes. - Preserve `is_active` behavior. - Add cancellation tokens
through controller/service/repository calls.

### 2. Pagination validation

For every list endpoint: - `page >= 1` - sensible default `pageSize` -
enforce a maximum page size - return total count - deterministic
ordering

### 3. Environment cleanup

Frontend must use only: `VITE_API_BASE_URL=http://localhost:5211`

Remove obsolete source usage of separate Identity/MasterData base URLs.
Do not commit secrets.

### 4. Error consistency

Verify Identity and MasterData both use the same `ApiResponse<T>`
behavior for validation, unauthorized, forbidden, not-found and server
errors.

## Tests

-   Search Departments by partial code/name.
-   Search Lookup Types by code/name.
-   Search Lookup Values by code/label within a lookup type.
-   Verify paging after filtering.
-   Verify no unbounded API response.
-   `dotnet build`
-   backend tests
-   `npm run lint`
-   `npm run build`

## Definition of Done

All existing search boxes are backed by real server-side search and all
validation/build tests pass.

## Stop condition

Report changed files, migrations/indexes, tests and results. Do not
start Phase 3B automatically.
