# Dwar --- Phase 4D: Admin Dashboard and Navigation

## Objective

Turn the existing admin shell into a permission-aware operational entry
point without inventing fake analytics.

## Requirements

-   Navigation generated from real enabled features and user
    permissions.
-   Tenant/site context selector only if Phase 4A--4C approved it.
-   Dashboard cards show only real API-backed information.
-   No fake counts or placeholder business metrics.
-   Responsive desktop/mobile admin layout.
-   Lazy-load feature routes.
-   Proper loading/empty/error states.
-   Reuse design-system tokens.
-   No raw hex values inside feature components.

## Dashboard data

Create dedicated lightweight summary endpoints only for metrics actually
approved by product requirements. Do not load entire datasets to
calculate counts in the browser.

## Tests

-   permission-specific navigation;
-   tenant/site context behavior;
-   responsive navigation;
-   unauthorized routes;
-   API failure state.

STOP after validation.
