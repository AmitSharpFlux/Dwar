# Dwar --- Phase 4C: Membership and Scoped Access

## Objective

Connect Identity users to approved tenant/site boundaries without
sharing databases directly between microservices.

## Design requirement

Before implementation decide: - whether a user may belong to multiple
organizations; - whether a user may belong to multiple
sites/properties; - whether role/permission assignment is global or
membership-scoped; - invitation/onboarding behavior; - membership
statuses.

These are business decisions. Do not invent them.

## Service-boundary rule

Identity and business services communicate through APIs/events. Do not
create cross-service SQL joins or foreign keys into another service's
database.

## After approval

Implement: - membership entity/entities; - active/inactive lifecycle; -
scoped authorization; - admin membership management UI; - searchable
user/organization/site selectors through approved APIs; - audit trail; -
tests preventing unauthorized scope escalation.

## Definition of Done

A user's accessible tenant/site data is deterministic, server-enforced
and covered by tests.

STOP.
