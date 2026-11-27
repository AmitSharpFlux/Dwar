# UI test suite (all pages)

Tests every page of the web app with Playwright against an **in-memory stand-in API** (`mock-api.mjs`), so it runs
without the backend or database. Only the frontend dev server must be running (`npm run dev` → http://localhost:5173).

    npm install
    npx playwright install chromium
    npm test

What it checks
- Every route (35 pages incl. create/edit forms) at desktop 1440px and phone 390px: renders the right heading,
  no JavaScript/console errors, every API call answered, no horizontal page scroll.
- Desktop: consistent control sizes (40px buttons/inputs, 32px in tables, 36px pager) and an axe-core
  accessibility scan (WCAG 2.1 A/AA).
- Interactions: login, header context switch, search, pagination, show inactive, create/edit/duplicate/validation,
  deactivate/reactivate with confirmation, roles/permissions, users, memberships/invitations, buildings, units,
  residents (register/approve/assign/remove/deactivate/reactivate), activity log filter, language switch,
  forbidden page, sign out — each with the expected popup.

Output: `out/ui-suite/results.json` and screenshots in `out/ui-suite/shots/`.
