# Dwar --- Phase 3B: Security and Authorization Hardening

## Objective

Apply the existing database-driven permission architecture consistently
to MasterData and the React UI.

## Permission model

Do not authorize by hardcoded role names. Use permission codes.

Create/seed permission codes for the existing MasterData capabilities,
for example: - DEPARTMENTS_VIEW - DEPARTMENTS_CREATE -
DEPARTMENTS_UPDATE - DEPARTMENTS_DEACTIVATE - LOOKUP_TYPES_VIEW -
LOOKUP_TYPES_CREATE - LOOKUP_TYPES_UPDATE - LOOKUP_TYPES_DEACTIVATE -
LOOKUP_VALUES_VIEW - LOOKUP_VALUES_CREATE - LOOKUP_VALUES_UPDATE -
LOOKUP_VALUES_DEACTIVATE

Use the project's established naming convention if equivalent codes
already exist.

## Backend

-   Apply dynamic authorization policies to MasterData endpoints.
-   Keep authentication in downstream APIs; Gateway remains routing
    infrastructure.
-   Return standardized 401/403 envelopes.
-   Never trust frontend visibility as authorization.
-   Add authorization tests.

## Frontend

Use `authStore.hasPermission()` to: - hide navigation items the user
cannot view; - hide/disable create/edit/deactivate controls; - prevent
unauthorized route access; - still handle backend 403 correctly.

Create reusable permission-aware route/action components only if they
reduce duplication and remain clearly named.

## Tests

Test at least: 1. Full-access admin. 2. Read-only MasterData user. 3.
User with no Department permission. 4. User with view but no update
permission. 5. Direct API attempt without permission -\> 403.

## Definition of Done

MasterData is protected by the same permission model as Identity, with
backend enforcement and matching frontend behavior.

STOP after reporting results.
