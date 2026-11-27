# Dwar — Frontend Guidelines (AI Instructions)

> Audience: any AI assistant or developer writing the React admin panel for Dwar.
> Stack: **React (Vite) + TypeScript, React Query, Zustand, a token-based design system.**

---

## 1. Folder Structure — Functionality-Based
No page or component is ever named generically. Every file name reflects the business functionality it implements.

```
src/
 ├── features/
 │    ├── auth/
 │    │    ├── pages/LoginPage.tsx
 │    │    ├── components/LoginForm.tsx
 │    │    ├── api/authApi.ts
 │    │    ├── hooks/useAuth.ts
 │    │    └── types/auth.types.ts
 │    │
 │    ├── departments/
 │    │    ├── pages/DepartmentListPage.tsx
 │    │    ├── pages/DepartmentFormPage.tsx
 │    │    ├── components/DepartmentTable.tsx
 │    │    ├── api/departmentApi.ts
 │    │    ├── hooks/useDepartments.ts
 │    │    └── types/department.types.ts
 │    │
 │    ├── lookup-management/
 │    │    ├── pages/LookupTypeListPage.tsx
 │    │    ├── pages/LookupValueListPage.tsx
 │    │    ├── components/LookupValueTable.tsx
 │    │    └── api/lookupApi.ts
 │    │
 │    └── users/
 │         ├── pages/UserListPage.tsx
 │         ├── pages/UserFormPage.tsx
 │         └── ...
 │
 ├── components/
 │    └── common/
 │         ├── SearchableDropdown/
 │         │    ├── SearchableDropdown.tsx
 │         │    ├── SearchableDropdown.types.ts
 │         │    └── useSearchableDropdown.ts
 │         ├── DataTable/
 │         ├── PageHeader/
 │         └── ConfirmDialog/
 │
 ├── api/
 │    ├── apiClient.ts            (axios instance, interceptors, base URL)
 │    └── endpoints.ts            (central list of API paths)
 │
 ├── store/                       (Zustand global state, split by concern)
 │    ├── authStore.ts
 │    └── uiStore.ts
 │
 ├── routes/
 │    └── AppRoutes.tsx           (route table — maps to feature pages, named per route)
 │
 ├── design-system/
 │    ├── tokens.ts               (colors, spacing, typography tokens)
 │    └── components/             (Button, Input, Select primitives)
 │
 └── App.tsx
```

**Rule**: `pages/` and `components/` inside a feature folder are always named after what they do — `DepartmentListPage.tsx`, `DepartmentFormPage.tsx` — never `Page1.tsx`, `Index.tsx`, `Component.tsx`.

---

## 2. The One Reusable Searchable Dropdown Component
This is the single component used **everywhere** a dropdown appears in the admin panel — it talks to the one generic backend endpoint (`GET /api/dropdowns/{key}`) described in `03_Dwar_Backend_Guidelines.md §4`.

### 2.1 Props contract
```ts
interface SearchableDropdownProps {
  dropdownKey: string;        // e.g. "departments", "order-status" — maps to backend provider key
  value: string | string[] | null;
  onChange: (value: string | string[] | null) => void;
  multiple?: boolean;
  placeholder?: string;
  disabled?: boolean;
}
```

### 2.2 Behavior
- Debounces user input (≈300ms) before calling the API.
- Calls `GET /api/dropdowns/{dropdownKey}?search=...&page=...&pageSize=20` via React Query (`useInfiniteQuery`) so results **page/scroll-load** rather than loading an entire table at once — required for scale ("millions of users," and dropdown sources that may grow to thousands of rows).
- Caches results per `dropdownKey` + search term via React Query's cache; short `staleTime` for frequently-changing lists, longer for stable ones.
- Renders loading, empty, and error states consistently (shared UI, not re-implemented per usage).
- Fully keyboard accessible (type to search, arrow keys, enter to select, escape to close).

### 2.3 Usage — every dropdown in the app looks like this, nothing custom per-feature:
```tsx
<SearchableDropdown
  dropdownKey="departments"
  value={form.departmentId}
  onChange={(v) => setForm({ ...form, departmentId: v })}
  placeholder="Select department"
/>
```
No feature ever fetches its own dropdown list, hardcodes options, or builds a separate `<select>` — that defeats the entire DB-driven design. If a new dropdown is needed, it is added on the backend (table + provider + registry key) and immediately usable here by passing the new `dropdownKey` — **zero new frontend code**.

---

## 3. API Layer
- One central `apiClient.ts` (axios instance) handles base URL, auth token attachment, and centralized error handling/toast.
- Each feature has its own `xxxApi.ts` with typed functions (`getDepartments()`, `createDepartment()`), never inline `fetch`/`axios` calls scattered inside components.
- All list endpoints (not just dropdowns) support `search`, `page`, `pageSize` — consistent with the backend's paging convention.

Dummy API base URL (replace with real, or ask if unclear):
```
VITE_API_BASE_URL=https://api.dwar.local/gateway
```

---

## 4. State Management
- **Server state** (anything from the API): React Query. Never duplicate server data into Zustand/Redux.
- **Client/global UI state** (auth session, sidebar collapsed, theme): Zustand, split into small stores by concern (`authStore`, `uiStore`) — never one giant global store.

---

## 5. Design System — built for scale and many users
- Token-based system (`design-system/tokens.ts`): colors, spacing, radii, typography defined once, consumed everywhere — no hardcoded hex codes or px values inside feature components.
- Base primitives (`Button`, `Input`, `Select`, `Table`, `Modal`) live in `design-system/components/` and are composed by feature components — never re-styled ad hoc per page.
- Performance practices required at this scale:
  - Route-based code splitting (`React.lazy` per feature page).
  - Virtualized long lists/tables (e.g. `react-window`) for any list that can grow large.
  - Memoize expensive list/table rows (`React.memo`), stable callbacks (`useCallback`).
  - Debounce all search inputs (dropdown and table filters alike).
  - Server-side pagination/search everywhere — never fetch-all-then-filter-client-side.

---

## 6. Naming Conventions
| Item | Convention | Example |
|---|---|---|
| Feature folder | kebab-case, functionality name | `lookup-management/` |
| Page component | `<Feature><Purpose>Page.tsx` | `DepartmentListPage.tsx` |
| Reusable component | PascalCase, functionality name | `SearchableDropdown.tsx` |
| API file | `<feature>Api.ts` | `departmentApi.ts` |
| Hook | `use<Feature>` | `useDepartments.ts` |
| Type file | `<feature>.types.ts` | `department.types.ts` |

No file is ever named `index.tsx` alone without a clear parent folder context, `Component1.tsx`, `NewPage.tsx`, or similar — every name must say what business function it serves.

---

## 7. Testing
- React Testing Library + Jest (or Vitest) — one test file colocated per component/page, named `<Component>.test.tsx`.
- Priority: `SearchableDropdown` gets thorough tests (search debounce, pagination, selection) since every feature depends on it.

---

## 8. Feedback & Confirmation Pattern — Mandatory

All features use the shared global feedback components. Feature pages must never build their own toast, alert popup, or confirmation modal.

- Toast system: `src/components/common/Toast/`, accessed through `useToast()`.
  - Every mutating action — create, update, save, delete, deactivate/reactivate, role assignment, permission assignment, and relationship removal — must show a clear success toast when it completes.
  - Every failed mutation must show an error toast using the backend `ApiResponse<T>` `message` and `errors` values. Use a generic fallback only when the API provides no usable message.
  - Never leave a mutation silently successful and never use a raw `console.error` as user feedback.
  - `useToast()` exposes `showSuccess(message)`, `showError(message)`, `showWarning(message)`, `showInfo(message)`, `showToast(options)`, and `dismissToast(id)`.

- Confirmation system: `src/components/common/ConfirmDialog/`, accessed through `useConfirm()`.
  - Every destructive or consequential state-changing action — including delete, deactivate, reactivate, remove role, and remove permission — must await the shared confirmation dialog before its API call fires.
  - Use `const confirm = useConfirm()` and proceed only when `await confirm({ title, message, confirmLabel, variant })` resolves to `true`.
  - Cancellation resolves to `false` and must not call the API.

The global providers are mounted once in `src/App.tsx`. Do not add provider setup or feedback state to individual feature pages.
