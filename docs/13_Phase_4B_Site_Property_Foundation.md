# Dwar --- Phase 4B: Site / Property Foundation

## Prerequisite

Phase 4A terminology and tenancy model must be approved and implemented.

## Objective

Create the next ownership level beneath the tenant, if required by the
approved Dwar domain.

Examples of terminology that require stakeholder confirmation: - Site -
Property - Community - Building complex

Do not invent the final term.

## Vertical slice

DB -\> API -\> Admin UI -\> permissions -\> tests.

## Data rules

-   tenant/organization foreign key;
-   UUID ID;
-   `is_active`;
-   audit columns;
-   code/name as appropriate;
-   indexes on tenant ID, active state and searchable fields;
-   uniqueness scoped to the tenant where appropriate.

## API

-   paginated list scoped to authorized tenant;
-   search;
-   get by ID;
-   create;
-   update;
-   soft deactivate;
-   dropdown provider if this entity is selectable elsewhere.

## UI

-   list page;
-   form/detail page;
-   SearchableDropdown for all selectable reference data;
-   shared Toast and ConfirmDialog;
-   permission-gated actions.

## Tests

Include cross-tenant access tests and pagination/search tests.

STOP after successful vertical-slice verification.
