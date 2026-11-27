# Dwar — Database Guidelines (AI Instructions)

> Audience: any AI assistant or developer generating PostgreSQL schema, migrations, or queries for Dwar.
> Follow this document exactly and consistently across every table, in every microservice database/schema.

---

## 1. Engine & Conventions
- **Engine**: PostgreSQL (latest stable, e.g. 16.x).
- **Migration tool**: EF Core Code-First migrations, one migration project per microservice.
- **Casing**: `snake_case` for schemas, tables, and columns (PostgreSQL convention). C# entity classes stay `PascalCase`; EF Core mapping converts case.
- **Table names**: plural, snake_case → `users`, `departments`, `lookup_values`.
- **Primary key column**: always named `id`, type `uuid` (generated via `gen_random_uuid()` or app-side `Guid.NewGuid()`). Do not use plain auto-increment integers for new tables unless there is a specific, justified reason (e.g. a pure sequence table).
- **Foreign key column**: `<referenced_table_singular>_id`, e.g. `department_id`, `role_id`.

### Note on "bit" vs "boolean"
PostgreSQL does not have a SQL-Server-style `bit` flag type for booleans — the correct, equivalent type is **`boolean`**. Everywhere this document or any instruction says "bit column," implement it as a PostgreSQL `boolean` column. Do not use the PostgreSQL `bit`/`bit varying` type (that is for literal bit strings, not true/false flags).

---

## 2. Mandatory Columns — every single table must have these

| Column | Type | Default | Notes |
|---|---|---|---|
| `id` | `uuid` | `gen_random_uuid()` | Primary key |
| `is_active` | `boolean` | `true` | **Required on every table, no exceptions.** Used instead of hard delete. |
| `created_at` | `timestamptz` | `now()` | UTC |
| `created_by` | `uuid` (nullable, FK → users.id) | — | Who created the row |
| `updated_at` | `timestamptz` (nullable) | — | UTC, set on update |
| `updated_by` | `uuid` (nullable, FK → users.id) | — | Who last updated the row |

Optional, add when soft-delete distinct from deactivation is needed:
| `is_deleted` | `boolean` | `false` | Only add this if the business needs to distinguish "temporarily inactive" from "deleted." Otherwise `is_active = false` is sufficient. |

**Rule**: Never physically `DELETE` business data. Set `is_active = false` (and `is_deleted = true` if that column exists). Reference/lookup data must also carry `is_active` so it can be phased out without breaking historical records that reference it.

---

## 3. Database-per-Service Strategy
Each microservice owns its own **schema** (minimum) or **database** (preferred at scale) — never share tables directly across services; services communicate via APIs, not shared SQL joins.

Recommended starting layout (single PostgreSQL server, one schema per service — split into separate databases later if needed):

```
dwar_db
 ├── identity        (schema: users, roles, permissions, role_permissions, user_roles)
 ├── master_data      (schema: lookup_types, lookup_values, departments, countries, ...)
 └── <business_module> (one schema per business microservice, added incrementally)
```

### Dummy connection strings (replace with real values — or share them and they'll be substituted)
```
# Identity service
Host=localhost;Port=5432;Database=dwar_identity_db;Username=dwar_user;Password=CHANGE_ME;

# Master Data service
Host=localhost;Port=5432;Database=dwar_masterdata_db;Username=dwar_user;Password=CHANGE_ME;
```
Connection strings live in each service's configuration/secrets store — **never hardcoded in source files**.

---

## 4. The Dropdown / Lookup Data Model
Dwar uses **two complementary patterns** so every dropdown in the system — however simple or complex — is backed by a real table and served through one generic API (see backend guidelines).

### 4.1 Generic simple lookups (for small, static-ish value lists: status, priority, gender, etc.)
```sql
CREATE TABLE lookup_types (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code          varchar(100) NOT NULL UNIQUE,   -- e.g. 'ORDER_STATUS'
    name          varchar(200) NOT NULL,
    description   text,
    is_active     boolean NOT NULL DEFAULT true,
    created_at    timestamptz NOT NULL DEFAULT now(),
    created_by    uuid,
    updated_at    timestamptz,
    updated_by    uuid
);

CREATE TABLE lookup_values (
    id             uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    lookup_type_id uuid NOT NULL REFERENCES lookup_types(id),
    code           varchar(100) NOT NULL,          -- e.g. 'PENDING'
    label          varchar(200) NOT NULL,          -- e.g. 'Pending'
    sort_order     integer NOT NULL DEFAULT 0,
    is_active      boolean NOT NULL DEFAULT true,
    created_at     timestamptz NOT NULL DEFAULT now(),
    created_by     uuid,
    updated_at     timestamptz,
    updated_by     uuid,
    UNIQUE (lookup_type_id, code)
);

CREATE INDEX idx_lookup_values_type_active ON lookup_values (lookup_type_id, is_active);
```
This single pair of tables can serve **any** number of simple dropdowns (statuses, priorities, genders, etc.) without new tables — controlled entirely through the admin panel.

### 4.2 Dedicated master/entity tables (for real business entities that are also used as dropdowns: Departments, Countries, Categories, etc.)
Each gets its **own table**, but always follows the same shape:
```sql
CREATE TABLE departments (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code         varchar(50) NOT NULL UNIQUE,
    name         varchar(200) NOT NULL,
    sort_order   integer NOT NULL DEFAULT 0,
    is_active    boolean NOT NULL DEFAULT true,
    created_at   timestamptz NOT NULL DEFAULT now(),
    created_by   uuid,
    updated_at   timestamptz,
    updated_by   uuid
);

CREATE INDEX idx_departments_active ON departments (is_active);
CREATE INDEX idx_departments_name_trgm ON departments USING gin (name gin_trgm_ops); -- for fast search-as-you-type
```

**Rule of thumb**: if the entity only ever exists to populate a dropdown and has no other attributes/relationships → use `lookup_types` / `lookup_values`. If the entity is a first-class business object with its own attributes/relationships (e.g. Department has a manager, a cost center) → give it a dedicated table, still following the shape above.

Every such dropdown-eligible table must be **registered** in the backend's dropdown provider registry (see `03_Dwar_Backend_Guidelines.md §4`) so it becomes instantly available through the one generic dropdown API — no new endpoint required.

---

## 5. Indexing Rules
- Every foreign key column gets a B-tree index.
- Every table gets an index that includes `is_active` if it is regularly filtered by it (almost all list/dropdown queries are).
- Enable the `pg_trgm` extension once per database for fast partial-text search used by searchable dropdowns:
  ```sql
  CREATE EXTENSION IF NOT EXISTS pg_trgm;
  ```
- Add a trigram GIN index on any text column used for dropdown "search as you type" (`name`, `label`, `code`).

---

## 6. Roles & Permissions (also database-driven)
Do not hardcode role checks like `if (role == "Admin")` in code. Model roles/permissions as data:
```sql
CREATE TABLE roles (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name        varchar(100) NOT NULL UNIQUE,
    is_active   boolean NOT NULL DEFAULT true,
    created_at  timestamptz NOT NULL DEFAULT now(),
    created_by  uuid,
    updated_at  timestamptz,
    updated_by  uuid
);

CREATE TABLE permissions (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code        varchar(150) NOT NULL UNIQUE,       -- e.g. 'USERS_CREATE'
    name        varchar(200) NOT NULL,
    is_active   boolean NOT NULL DEFAULT true,
    created_at  timestamptz NOT NULL DEFAULT now(),
    created_by  uuid,
    updated_at  timestamptz,
    updated_by  uuid
);

CREATE TABLE role_permissions (
    role_id       uuid NOT NULL REFERENCES roles(id),
    permission_id uuid NOT NULL REFERENCES permissions(id),
    is_active     boolean NOT NULL DEFAULT true,
    PRIMARY KEY (role_id, permission_id)
);
```

---

## 7. Migration Discipline
- One EF Core migration per logical change; descriptive migration names (`AddDepartmentsTable`, not `Migration1`).
- Never edit a migration that has already been applied to a shared environment — create a new one.
- Seed reference data (initial `lookup_types`, initial `roles`/`permissions`) through EF Core `HasData` seeding or a dedicated idempotent seed script, not manual SQL run once and forgotten.

---

## 8. Checklist before any table is considered "done"
- [ ] Table name is plural snake_case
- [ ] `id uuid` primary key
- [ ] `is_active boolean not null default true`
- [ ] `created_at`, `created_by`, `updated_at`, `updated_by` present
- [ ] Foreign keys named `<table_singular>_id` and indexed
- [ ] If used as a dropdown source: has `code`/`name` (or `label`) + `sort_order`, indexed for search, and registered in the backend dropdown provider registry
- [ ] No hard-delete logic anywhere referencing this table
