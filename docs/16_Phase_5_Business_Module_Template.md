# Dwar --- Phase 5: Business Module Implementation Template

## Purpose

Use this file for every new real business module after the foundation is
approved.

## Mandatory input before coding

The stakeholder must define: 1. Module name. 2. Purpose. 3. Actors. 4.
Create/update/view permissions. 5. Fields. 6. Required dropdowns. 7.
Relationships. 8. Status/workflow. 9. Validation rules. 10. Who can
transition each status. 11. Notifications. 12. Mobile requirements. 13.
Reporting requirements. 14. Retention/audit requirements.

If any workflow-critical item is missing, ask before coding.

## Step 1 --- Domain design

Produce: - entity model; - state machine if applicable; - API
contract; - permission codes; - indexes; - UI routes; - test scenarios.

## Step 2 --- Database

Follow Dwar DB guidelines: - UUID; - snake_case; - `is_active`; - audit
columns; - indexed FKs; - no hard deletes; - descriptive EF migration.

## Step 3 --- Backend

Use functionality-based folders: `Modules/<BusinessFeature>/...`

Controller -\> service interface -\> service -\> repository interface
-\> repository.

Use DTOs and `ApiResponse<T>`. Use async/cancellation. Use permission
policies. Use pagination/search.

## Step 4 --- Gateway

Expose only required service routes. Keep business logic out of Gateway.

## Step 5 --- Admin frontend

Create: `features/<business-feature>/`

Use: - typed feature API; - React Query; - shared SearchableDropdown; -
Toast; - ConfirmDialog; - permission-aware actions; - server-side
search/pagination.

## Step 6 --- Tests

Unit + integration + frontend tests + manual acceptance test.

## Step 7 --- Report and STOP

Do not begin the next module automatically.
