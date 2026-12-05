# EduHub final cumulative development update

Install this ZIP **instead of** Core Update, on the existing Arabic Release + Password Update. Do not create a new SQL database locally. Stop both servers and save all changes first. This patch is intended for your existing solution, not a standalone repository. It preserves existing appsettings, PasswordsController.cs, UserSecretsId (if present), node dependency versions and data files. The build script adds only Video.js to the frontend and updates the existing npm lock. Backups are stored next to the project, not in Git.

## One command (Windows PowerShell inside Visual Studio)

Extract to `D:\films\EduHub_Final_Update`, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "D:\films\EduHub_Final_Update\Install-Final.ps1" -ProjectRoot "D:\films\EduHub_Arabic_Release\EduHub" -UpgradeLocalDatabase
```

The installer copies source files, backs up overwritten files, builds the solution, runs basic tests, installs Video.js, builds React, runs npm audit, and (only with the switch) makes and verifies a SQL Server backup before applying the additive SQL script. If any command fails, stop and inspect the error. Do not delete the database. If the backup helper fails because the SQL backup directory or Windows permissions are unavailable, back up in SSMS and execute `database/Upgrade-Features.sql` there. Run the installer in Windows PowerShell (not cmd). Visual Studio may ask to reload files: accept after saving local edits. If Core Update was installed already, the schema script is designed to be repeatable.

## Fill in your real settings privately

In the project root, start with Stripe (test only):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Configure-Integrations.ps1 -Stripe
```

Enter the sandbox secret key and the matching webhook signing secret in the masked prompts. Existing User Secrets are retained. If no signing secret yet, use Stripe CLI `stripe login`, then `stripe listen --events checkout.session.completed,checkout.session.expired --forward-to http://localhost:5080/api/payments/webhook` in its own terminal. Use the signing secret it displays for this local CLI session. Do not share secrets, commit them, or copy local webhook secrets to a hosted endpoint. Restart the backend after setting secrets. The app intentionally refuses live payment keys. Use test payment cards only.

Other switches can be configured independently: `-Storage`, `-Email`, `-Video`, `-Certificate`. Storage requires a private Azure container and connection string; Email requires verified sender and SMTP credentials; Video requires FFmpeg installed on the host (H.264/AAC encoder and JPEG support); Certificate needs a Unicode font installed on the host (defaults to Windows Arial or Linux DejaVu Sans). No font files or FFmpeg executable are included. Without these settings, media remains local, FFmpeg processing is disabled, and email remains a local .eml test unless SMTP is configured. The certificate has a browser print fallback. Run the scripts only in a trusted local environment; User Secrets are for development and not an encrypted vault.

## Start after successful build and schema upgrade

```powershell
# Terminal 1, solution root
dotnet run --project backend/EduHub.Web --no-build --urls http://localhost:5080
# Terminal 2, frontend folder
npm run dev
```

The app is local at http://localhost:5173. See docs/FINAL-CODE-MAP.md, docs/FINAL-CHECKLIST.md and docs/DEPLOYMENT.md. Configure the hosted backend environment from docs/Azure-AppSettings.example.json (example only, never fill real credentials in a tracked file). Generate frontend/vercel.json with the existing Configure-Vercel.ps1 script after Azure backend has an HTTPS URL. Use the real public origin for Stripe and email links. For large video uploads use the same-origin Azure-hosted frontend/backend; Vercel proxy may limit payload sizes/time. This patch does not create external accounts, deploy cloud resources or enable real charges.

## Verification status

Source update only. The authoring environment lacks .NET SDK, SQL Server and access to your installed npm dependencies; no end-to-end build or functional test of this cumulative patch is claimed. The new test project uses SQLite in-memory for repository integration only; production SQL remains SQL Server. FFmpeg encoding is synchronous and limited to one concurrent job; a production-scale platform needs a queue, malware scanning, resource limits and monitoring. PDF uses the LGPL community port of iTextSharp, not commercial iText 7/8; verify package license and font rendering before publishing. LinkedIn sharing opens the share dialog and requires a public certificate URL; not automatic profile credential registration. Test mode is the only payment mode. UI uses React/custom CSS rather than all specified frontend libraries. Existing backend files still include compact legacy methods; new React page files and features are separated, not a complete rewrite. .NET 8 target kept for compatibility with your current setup; review supported runtime versions before any real production service.
