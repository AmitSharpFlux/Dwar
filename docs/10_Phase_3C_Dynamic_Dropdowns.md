# Dwar --- Phase 3C: Complete Dynamic Dropdown Framework

## Objective

Remove the current limitation where each simple lookup type needs
explicit code registration.

## Required behavior

If an active lookup type exists with code such as: `PRIORITY`

and it contains active lookup values, the generic dropdown endpoint must
be able to resolve a stable normalized key such as: `priority`

without adding a new controller or frontend component.

## Architecture

Keep two source categories:

### Generic lookup source

`lookup_types` + `lookup_values` - statuses - priorities - categories
with no independent domain behavior

### Dedicated entity provider

Dedicated tables such as Departments continue to use explicit providers
when they are first-class business entities.

## Safety

-   Never treat `{key}` as a raw table name.
-   Never dynamically construct arbitrary SQL from the key.
-   Resolve generic keys through lookup type data.
-   Dedicated providers take precedence over generic fallback when keys
    collide.
-   Return 404 for unknown/inactive keys.
-   Return only active lookup values.
-   Keep search + pagination.

## Frontend

Do not create another dropdown component. Continue using the existing
`SearchableDropdown`.

## Acceptance test

1.  Create lookup type `PRIORITY` in admin UI.
2.  Add Low, Medium, High.
3.  Without code changes or restart-specific registration, request
    dropdown key `priority`.
4.  Confirm values appear.
5.  Deactivate Medium and confirm it disappears.
6.  Verify search and pagination.

## Definition of Done

New simple lookup types become usable as dropdowns through
data/configuration alone.

STOP and report before continuing.
