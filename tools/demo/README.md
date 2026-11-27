# Demo data and role scenarios

Run from this folder with the full stack running (gateway on http://localhost:5211, frontend on http://localhost:5173).
Requires Node 22; the UI scenarios need `npm i playwright` and `npx playwright install chromium`.

    node seed-demo.mjs        # creates/updates the "Sunrise Residency Group" demo society (safe to re-run, never deletes)
    node scenarios-api.mjs    # role/permission scenarios through the API (read-only)
    node scenarios-ui.mjs     # logs into the web app as each demo account, screenshots in ./out/demo (read-only)

All demo accounts use the password `Demo@12345`. The admin account is read from the script (admin@dwar.local).
