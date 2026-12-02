# Dwar Android — Resident Self-Service

Phase 6 scope (docs/22): sign in, session restore, resident home (profile, Community status, assigned units),
Community registration, resubmitting a rejected registration, sign out. Residents cannot assign units to themselves.

## Run locally
1. Start the backend (Gateway on 5211 plus the Identity, MasterData, Organization and Resident APIs), each with
   `dotnet run --project src/<Service> --launch-profile http`.
2. Open this folder in Android Studio (JDK 17) and run the `app` configuration on an emulator.
   Debug builds call the Gateway at `http://10.0.2.2:5211/` (the host machine as seen from the emulator).
   Plain HTTP is allowed only for 10.0.2.2/localhost and only in debug builds.

Command line: `./gradlew :app:assembleDebug`, `./gradlew :app:testDebugUnitTest`, `./gradlew :app:lintDebug`.
Release: `./gradlew :app:assembleRelease -Pdwar.gatewayUrl=https://<your-gateway>/` (HTTPS only).

## Account setup a resident needs (configured in the admin panel, not in the app)
- An active Organization and Community membership — otherwise the Community list is empty.
- A role with `RESIDENTS_CREATE` (register), `RESIDENTS_RESUBMIT` (resubmit) and `LOOKUP_VALUES_VIEW`
  (needed to load the `resident-type` dropdown).

## Structure
- `core/` — network (Retrofit API, error mapping, auth interceptor), session (expiry handling), secure token
  storage, paging, DI, theme.
- `feature/auth`, `feature/dropdown`, `feature/resident` — each split into `data/` (repository),
  `viewmodel/` and `ui/`. Screens never call Retrofit directly.
- `feature/dropdown/ui/SearchableDropdown` — the one reusable dropdown for `/api/masterdata/dropdowns/{key}`.

## Push notifications (Firebase)
Notifications are written by the Resident API in the language chosen in the app (English, मराठी, हिंदी); the app
registers its Firebase token and language after sign-in and again whenever the language changes.
1. Firebase console → project settings → add an Android app with package `com.dwar.app` → download
   `google-services.json` to `Dwar_android/app/google-services.json` and rebuild. Without the file the app still builds;
   push is just off.
2. Firebase console → project settings → Service accounts → "Generate new private key" → save it outside git (e.g.
   `Dwar_backend/secrets/firebase-service-account.json`) and point the Resident API at it:
   `dotnet user-secrets set "Firebase:CredentialsPath" "<full path to the json>" --project src/Dwar.Resident.Api`
   (or set the environment variable `Firebase__CredentialsJson` to the file's content on a server). Restart the API.
Both files are git-ignored. Texts: `Dwar_backend/src/Dwar.Resident.Api/Localization/notification-texts.json`
(run `node tools/i18n/export-android.cjs` after editing).
