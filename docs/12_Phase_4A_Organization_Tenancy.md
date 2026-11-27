# Dwar --- Phase 4A: Organization / Tenant Foundation

## Important

This phase introduces a scalable ownership boundary for future business
data. Confirm the terminology with the stakeholder before
implementation: `Organization`, `Society`, `Community`, `Company`, or
another domain name.

Do not silently choose business terminology if the product requirement
has not defined it.

## Objective

Provide a tenant/organization boundary so future records are not
globally mixed.

## Design first

Before coding, produce: - proposed entities; - relationships; - tenant
isolation rules; - permission scope; - migration plan; - API routes; -
UI routes; - acceptance tests.

Wait for approval if terminology or ownership rules are ambiguous.

## Expected technical pattern

Once approved: - create a dedicated business service/module according to
service boundaries; - UUID keys; - `is_active`; - audit fields; -
indexed tenant foreign keys; - unique constraints scoped correctly; -
server-side search/pagination; - permission policies; - no cross-tenant
data leakage.

## Suggested vertical slice

Organization list -\> create -\> view -\> update -\> deactivate.

## Security acceptance test

A user scoped to Organization A must never retrieve or mutate
Organization B data by changing IDs manually.

## Definition of Done

Tenant ownership is explicit and tested before Sites/Properties or other
tenant-owned modules are created.

STOP.
