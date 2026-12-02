# Files (images, PDF) and Email

## Uploads

Upload first, then save the returned id with the record:

1. `POST /api/resident/files` (multipart: `file`, `purpose`) → `{ id, url, … }`
   - `purpose`: `VISITOR_PHOTO`, `DAILY_HELP_PHOTO`, `PROFILE_PHOTO` (JPG/PNG/WebP) or `RESIDENT_DOCUMENT` (also PDF).
   - Max 10 MB. The type is checked from the file content, not the name. 100 uploads per user per day.
2. Attach the id: `photoFileId` on walk-in visits and daily help, `PUT /api/resident/me/photo`,
   `POST /api/resident/me/documents`, `POST /api/resident/residents/{id}/documents` (admins).

Records return signed links (`photoUrl`, `url`): `/api/resident/files/{id}/content?exp=…&sig=…`. They work without the
sign-in token (so `<img>` and the phone can show them), are valid 12–24 hours and are only given to users who may see
the record. Unused uploads are deleted after a day; removed files after a week.

### Where files are stored

Now: on the Resident API server, in `Storage:LocalRoot` (default `App_Data/uploads` under the API folder; back it up,
it is git-ignored). Settings (`appsettings` / environment):

| Setting | Default | |
|---|---|---|
| `Storage:LocalRoot` | `App_Data/uploads` | Folder for files |
| `Storage:MaxUploadBytes` | `10485760` | |
| `Storage:UrlSigningKey` | derived from `Jwt:SigningKey` | Optional own key for file links |
| `Storage:PublicPathPrefix` | `/api/resident/` | Gateway path of the Resident API |

### Moving to S3 later

Only the storage class changes; database rows, links and the apps stay the same.

1. Add the `AWSSDK.S3` package and a class `S3FileStorage : IFileStorage` (`Modules/Files/Services/FileStorage.cs`):
   `SaveAsync` → `PutObject`, `OpenReadAsync` → `GetObject`, `DeleteAsync` → `DeleteObject`, and
   `DirectReadUrlAsync` → a pre-signed GET URL (the API then redirects to S3 instead of streaming).
2. In `ServiceRegistration.cs`, register it instead of `LocalFileStorage` when `Storage:Provider` is `S3`.
3. Copy the existing files: `aws s3 sync App_Data/uploads s3://<bucket>/` (keys are the same relative paths).

## Email

Queued in the database (`email_messages`, in both Identity and Resident databases) and sent by a background worker
with retries (1, 5, 15, 60 minutes). Emails are written in the user's language (English, Marathi, Hindi).

| Email | Sent by | When |
|---|---|---|
| Welcome | Identity | Someone creates their own account |
| Account created + set-password link (72 h) | Identity | An admin creates a user |
| Password reset link (1 h, one use) | Identity | "Forgot password?" on web or app |
| Password changed | Identity | After a reset |
| Registration approved / rejected | Resident | Admin decides on a pending registration |

Reset links open the web app: `{Email:AppUrl}/reset-password?token=…`.

### SMTP settings (both Identity API and Resident API)

Without `Email:Host` nothing is sent: each email is saved as an `.eml` file in `App_Data/emails` (open it with Outlook
or any mail app). To send for real, set these with `dotnet user-secrets` (development) or environment variables
(`Email__Host`, …) on the server — never in git:

```
cd Dwar_backend/src/Dwar.Identity.Api      # then the same in src/Dwar.Resident.Api
dotnet user-secrets set "Email:Host" "smtp.gmail.com"
dotnet user-secrets set "Email:Port" "587"
dotnet user-secrets set "Email:Security" "StartTls"        # SslOnConnect for port 465
dotnet user-secrets set "Email:Username" "you@example.com"
dotnet user-secrets set "Email:Password" "<app password>"
dotnet user-secrets set "Email:FromAddress" "you@example.com"
dotnet user-secrets set "Email:FromName" "Dwar"
dotnet user-secrets set "Email:AppUrl" "http://localhost:5173"   # the web app address used in links
```

Gmail needs an "app password" (Google account → Security → 2-Step Verification → App passwords). Amazon SES,
SendGrid, Microsoft 365 and others work the same way with their SMTP host and credentials.
