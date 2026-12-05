> **Historical reference.** This file describes an earlier development stage. For the current source, deployment and verification status, see [FINAL-START-HERE.md](FINAL-START-HERE.md). Do not apply old patches or treat older limitations/test results as current.

> Historical Core Update notes. For this cumulative version, see FINAL-CODE-MAP.md and FINAL-CHECKLIST.md.

# EduHub — Core feature update

This is a source-code patch for the Arabic Release + Password Update, not a new project. Keep the installed React/Vite versions and package-lock.json. It does not replace appsettings.json, appsettings.Development.json, PasswordsController.cs, uploaded files, or the SQL database. It changes the files under `files/` only.

## Apply once (Visual Studio Community)
1. Stop both dev servers (Ctrl+C in each terminal) and save open edits. Keep the current folder and database.
2. Extract this ZIP outside the project. Open Visual Studio Terminal (PowerShell), navigate to the extracted `EduHub_Core_Update` directory, and run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Apply-Update.ps1 -ProjectRoot 'D:\films\EduHub_Arabic_Release\EduHub'
```

The script copies source files and backs up every overwritten file in a sibling directory. It lists newly created files in `new-files.txt`. You can alternatively copy the contents of `files/` into the project root yourself after making a backup. If Visual Studio asks to reload edited documents, accept reload. Do not blindly overwrite any additional local custom edits.

3. Make a full SQL Server backup of `EduHub` in SSMS, outside Git. Select that database, open the new `database/Upgrade-Features.sql` from the project, and execute once. The script adds columns/tables and replaces the old unique payment session index with a composite one; it does not delete user, course, payment, or certificate rows. It is written to be repeatable. If SQL reports an error, stop; don't start the application or drop the database. Fresh EF-created databases use the new model automatically; the script is for an already initialized database.
4. Visual Studio: Build Solution (Ctrl+Shift+B). It must restore the new Azure.Storage.Blobs NuGet dependency (internet needed). No npm install needed because this patch uses existing React dependencies. In the frontend terminal run `npm run build` as a compile check. Do not treat a successful build as a functional test.
5. Start the usual two terminals:

```powershell
# Terminal 1, from the solution root
 dotnet run --project backend/EduHub.Web --no-build --urls http://localhost:5080
# Terminal 2, from frontend
 npm run dev
```

Use localhost:5173. Complete the formal testing phase after implementation. If the build fails, save the exact errors. Source rollback: restore overwritten files from the backup and remove new files listed in new-files.txt; the original app cannot use multi-course Stripe sessions reliably after new payments exist, so use a database backup for a full rollback. Do not restore over recent real user data without preserving it separately.

## External setup (no secrets in Git or chat)
- Stripe Sandbox: obtain a test secret key and the matching test webhook secret; locally set them using environment variables or .NET user secrets. Use Stripe CLI forwarding to `http://localhost:5080/api/payments/webhook`, subscribing to `checkout.session.completed,checkout.session.expired`. Hosted webhook uses the hosted backend URL. The CLI signing secret is not the hosted endpoint signing secret. Test cards only; no real payments. Confirm Stripe account eligibility rather than choosing a false country. The existing app intentionally refuses live keys.
- Azure: App Service, Azure SQL Database, and a Storage Account with a private container. `Media__AzureConnectionString` enables cloud uploads; `Media__AzureContainer=eduhub-videos` chooses its container. If not configured, local storage still works. Azure storage uses a connection string with shared key for read-only, short-lived SAS; keep the credential server-side. Cloud setup, permission and access tests remain necessary. Existing local videos are not automatically moved to Blob Storage. Use small demo files and the same-origin Azure-hosted app for large uploads if the Vercel proxy has size/time limits.
- Email: a real SMTP provider (verified sender, host, port, credentials). Set `Recovery__FrontendUrl` to the actual public site origin, `Recovery__From`, `Recovery__SmtpHost`, `Recovery__SmtpPort` (587), `Recovery__SmtpUsername`, `Recovery__SmtpPassword`; disable `Recovery__DevelopmentPickup` for hosted use. Existing recovery code remains untouched. Local .eml messages are private; do not commit them or share reset URLs.
- GitHub and Vercel: one repository, Vercel root `frontend`, API proxy to HTTPS Azure backend. Existing deployment guide has old Stripe/Blob notes; use this update's instructions instead for those features. No deployment has been performed. Use a fresh demo cloud database, disable demo seeding after bootstrap, do not import personal/local account credentials.

Example PowerShell environment settings (fill in your own values privately; do not paste keys into chat or commit them):

```powershell
$env:Stripe__SecretKey = '<your sandbox secret key>'
$env:Stripe__WebhookSecret = '<your matching webhook signing secret>'
$env:Stripe__FrontendUrl = 'http://localhost:5173'
# Restart dotnet run in this same terminal after setting the variables.
```

## What is implemented in this patch (source only, not yet validated on SQL Server)
- Cart checkout with multiple items, coupon pricing strategy, free enrollment, purchase history and printable demo receipt, pending checkout cancellation and Stripe expiration handling. Server checks expected totals, signed webhook and transactional fulfillment. Prevents overlapping pending checkouts. No real charges, payout or refund workflow.
- Instructor image upload (PNG/JPEG), local/optional private Azure video & image storage, read-only SAS after access checks, drag/drop and arrow-based section and lesson ordering.
- Student notes, bookmarks, course discussion questions and instructor replies, announcements and notification records, review helpful voting. Existing HTML5 player now attempts automatic completion on video end; manual completion still exists, so not verified watch-time tracking.
- Quiz choice, true/false and exact-text answers, optional feedback/explanation, server grading. Existing quizzes remain Choice by default.
- Admin coupons, student/instructor role changes for accounts without existing course/enrollment dependencies, account enable/disable, analytics for recorded sales and enrollments. Existing password features retained.

## Open requirements / scope differences
This is NOT a claim of full compliance or production readiness. Full backend compile and end-to-end SQL/Stripe/Azure tests were not possible in the authoring environment (no .NET SDK / SQL Server / cloud credentials). JavaScript/JSX syntax was checked, not bundled with the user's installed dependencies. The old app has a basic certificate PDF writer for ASCII and a browser print-to-PDF certificate supporting Arabic; this update does not replace it with iTextSharp or implement LinkedIn sharing. Video.js, automatic video transcoding/compression/thumbnail extraction, bulk upload, advanced reports and formal automated tests/CI, true payouts/refunds and a full privacy/security audit remain open. No forced password change after an admin reset is implemented. The React/CSS UI differs from Bootstrap 5/Progress.js prescribed in the track file. Document these differences, do not present them as completed. Public deployment requires secure configuration, secrets handling, dependency review, storage/provider verification, and appropriate user permissions; the demo is not intended for real customer data.
