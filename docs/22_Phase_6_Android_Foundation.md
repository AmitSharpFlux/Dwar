# Dwar — Phase 6 Android Foundation

Approved scope: Resident Self-Service only. Android uses Kotlin, Jetpack Compose Material 3, MVVM, Retrofit/OkHttp, Coroutines/StateFlow, Hilt, Navigation, Android Keystore-backed encrypted storage, and the Dwar Gateway.

## Gateway API contracts
- POST /api/identity/auth/login
- GET /api/identity/users/me
- GET /api/resident/me/overview
- GET /api/resident/me/available-communities
- POST /api/resident/me/community-registrations
- POST /api/resident/me/community-scopes/{scopeId}/resubmit
- GET /api/masterdata/dropdowns/{key}

## Security
Tokens are stored only through SecureTokenStore, backed by EncryptedSharedPreferences and an Android Keystore AES-GCM key. Passwords are never persisted. OkHttp attaches the bearer token centrally. The backend remains authoritative for authorization and Community isolation.

## Navigation
Login to session restore to resident dashboard to profile, Community status, and assigned units. Logout clears encrypted session data. Approval remains independent per Community.

## Implementation constraints
The resident relationship dropdown is retained as reusable database-backed dropdown infrastructure only. Residents cannot self-assign units.
