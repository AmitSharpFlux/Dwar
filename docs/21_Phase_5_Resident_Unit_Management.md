# Dwar — Phase 5: Resident & Unit Management (Approved Design)

## Status
Approved on 2026-10-15. This document specializes the Phase 5 template. Implementation is limited to Buildings, Units, Residents, resident Community scopes, resident–Unit assignments, resident reports, internal notifications, audit events, and transactional outbox processing.

## Ownership
`Dwar.Resident.Api` owns its PostgreSQL database and the tables `buildings`, `units`, `residents`, `resident_community_scopes`, `resident_unit_assignments`, `resident_audit_events`, `internal_notifications`, and `integration_outbox`. Organization/Community, Identity user/role/permission, and MasterData lookup records remain owned by their existing services and are validated through APIs; there are no cross-database foreign keys.

## Relationships
Organization → Community → optional Building → Unit. A single Resident profile may have multiple Community scopes, each with an independent approval status. Approved scopes may have multiple Unit assignments and Units may have multiple Residents.

## Lookups
MasterData lookup types: `UNIT_TYPE`, `OCCUPANCY_STATUS`, `RESIDENT_TYPE`, `RESIDENT_RELATIONSHIP`, `RESIDENT_APPROVAL_STATUS`. Initial values are development/reference seed data and remain manageable through Lookup Administration.

## Workflow
Pending → Approved or Rejected; Rejected → Pending; Approved → Inactive; Inactive → Approved. The API validates this explicit matrix independently of lookup configuration.

## Permissions
`BUILDINGS_VIEW`, `BUILDINGS_CREATE`, `BUILDINGS_UPDATE`, `BUILDINGS_DEACTIVATE`, `UNITS_VIEW`, `UNITS_CREATE`, `UNITS_UPDATE`, `UNITS_DEACTIVATE`, `RESIDENTS_VIEW`, `RESIDENTS_VIEW_CONTACT`, `RESIDENTS_CREATE`, `RESIDENTS_UPDATE`, `RESIDENTS_DEACTIVATE`, `RESIDENTS_REACTIVATE`, `RESIDENTS_RESUBMIT`, `RESIDENTS_ASSIGN_UNIT`, `RESIDENTS_REMOVE_UNIT`, `RESIDENTS_APPROVE`, `RESIDENTS_REJECT`, `RESIDENT_REPORTS_VIEW`. Permission records are seeded; role assignments remain database-configurable through the existing Admin UI.

## Notifications and audit
Resident submission, approval, rejection, Unit assignment, and Unit removal create internal notifications, audit records, and outbox events in the same transaction. Outbox processing is asynchronous, idempotent, retryable, and records failures. No external notification channels are included.

## Data rules
All tables use UUID keys, snake_case, `is_active`, audit columns, indexed scope/foreign-key fields, and soft deactivation. Unit numbers are unique by Building, or by Community for standalone Units. Assignment removal sets `is_active=false` and `end_date`. Contact fields require `RESIDENTS_VIEW_CONTACT`.

## API/UI scope
Server-side search and pagination are required. Admin routes cover Buildings, Units, Residents, assignments, and reports. Mobile-compatible `/me` contracts are included, but Android/iOS screens are excluded. Visitor Management, Deliveries, Amenities, Maintenance, and other modules are excluded.
