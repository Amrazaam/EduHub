# GitHub and hosted presentation setup

This is a deployment candidate, not a deployed or security-audited production service. The intended architecture is Browser → Vercel (React + same-origin API proxy) → Azure App Service (ASP.NET Core .NET 8) → Azure SQL Database (SQL Server-compatible). No frontend database credentials. A second option is to host the React build inside the ASP.NET service; this avoids proxy size/time limits and provides a useful fallback.

## 1. Validate locally first

From the solution root: `dotnet restore EduHub.sln`, `dotnet build EduHub.sln`, then `cd frontend`, `npm install`, `npm run build`. Stop on errors. Use README startup commands and run the regression checklist. Back up your existing SQL Server database and privately keep App_Data/media; do not commit either. Do not delete or recreate your existing local database.

## 2. GitHub

Create an empty repository in your own GitHub account (private is preferable while testing; grant evaluator access separately). In CMD at the root:

```cmd
git init
git add .
git status
git diff --cached --stat
git commit -m "Prepare Arabic EduHub release"
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/YOUR-REPO.git
git push -u origin main
```

If the folder is already a Git repo, keep its history and existing origin; do not reinitialize or force-push. Verify the remote URL with `git remote -v`. Review all staged files before committing. In particular do not include your personal .mp4 files, passwords, tokens, .bak/.mdf/.ldf, build output or node_modules. The bundled demo.mp4 is intentionally tracked. Check `git status` and verify the GitHub files. Commit generated `frontend/package-lock.json` after successful npm install.

## 3. Azure SQL and backend

Create an Azure SQL Database and an App Service with .NET 8 runtime; review cost and region before creating anything. Choose a distinct database for the hosted demo. Configure access from the App Service only (prefer private networking or restricted firewall rules), not open public access for every IP. Use a SQL user with appropriate initial schema creation permissions or provision schema administratively; do not give your app subscription-owner permissions. Copy the ADO.NET connection string from Azure, not your local Windows Authentication string.

In Azure App Service → Settings → Environment variables (App settings), set:

| Name | Value |
|---|---|
| ASPNETCORE_ENVIRONMENT | Production |
| ConnectionStrings__SqlServer | Azure SQL connection string, including secure credentials from Azure |
| Demo__Seed | false normally; explicitly true only to bootstrap controlled demo accounts on a fresh database |
| Demo__Password | Unique strong demo password, set only in Azure settings (not the default local password) |
| Stripe__FrontendUrl | https://YOUR-VERCEL-PROJECT.vercel.app |
| Stripe__SecretKey | Optional Stripe test-mode secret, never publish |
| Stripe__WebhookSecret | Optional matching webhook secret |
| Media__StoragePath | Optional absolute persistent writable storage path on the host |

The fresh database will be initialized by EF EnsureCreated and Identity roles; this is not a migrations solution for updating a production database. For a controlled presentation database, temporarily set Demo__Seed=true with a unique strong password, restart once, sign in, then set it false and remove the bootstrap password setting. On an existing database this does NOT reset old passwords; start with a fresh hosted database and never import the local demo admin credentials. Keep the hosted app private/restricted as suitable; do not publish access credentials. Seeded public courses include only short sample video content. For the presentation, use test accounts and non-personal videos. A public app is not suitable for sensitive user information without security/privacy review.

Publish via Visual Studio: right-click **EduHub.Web** → Publish → Azure → Azure App Service (Windows/Linux) → select app → Publish. Or run `dotnet publish backend/EduHub.Web -c Release -o release-backend` and deploy the output using Azure tooling. This route does not deploy React unless its built assets are copied into wwwroot first. In Azure logs verify startup and DB initialization. Open `https://YOUR-BACKEND.azurewebsites.net/api/health` and `/api/courses`.

For video persistence, prefer private Azure Blob using Media__AzureConnectionString and Media__AzureContainer; alternatively mount/configure a durable writable directory and set Media__StoragePath to that path. The bundled clip remains available from the app's App_Data/media fallback. Your previously uploaded personal files and local database do not automatically move to Azure. Do not rely on an ephemeral app directory for production uploads. A local database backup may contain credentials/personal information; do not publish or blindly restore it to the web.

## 4. Vercel

After the backend URL works, generate frontend configuration from a PowerShell terminal in the root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Configure-Vercel.ps1 -BackendUrl https://YOUR-BACKEND.azurewebsites.net
```

This creates `frontend/vercel.json` from a template. Alternatively copy `frontend/vercel.example.json` to `frontend/vercel.json` and replace the placeholder with your real HTTPS backend domain. Commit/push the generated file (public origin only; no secret).

On Vercel: Add New → Project → Import your GitHub repo → Root Directory = `frontend` → Framework Preset = Vite → Build command = `npm run build` → Output directory = `dist` → Deploy. Vercel must not run the .NET backend. Because React uses HashRouter, ordinary links remain under `/`; API rewrites are separate.

Check the Vercel domain `/api/health`, `/api/courses`, sign in, create a course, enroll and verify a certificate. Browser requests stay same-origin through Vercel rewrites; production cookies are Secure, and API responses are marked no-store. Verify Set-Cookie and X-CSRF-TOKEN in the real environment; do not disable CSRF to solve a proxy issue. If host/proxy limits interfere with video uploads or range streaming, use short demo clips and the same-origin Azure-hosted full application as fallback. No remote deployment has been performed or verified here.

## 5. Stripe (optional test-only)

Set test credentials in Azure settings, configure a Stripe test webhook for `https://YOUR-BACKEND.azurewebsites.net/api/payments/webhook` with events `checkout.session.completed` and `checkout.session.expired`, and set the frontend URL to the actual Vercel origin. Use Stripe-provided test card numbers only. Do not use real cards. Confirm cancelled/failed payments do not enroll and a verified paid test event enrolls once. If credentials are missing, checkout is intentionally unavailable. The core update implements multi-course test checkout, coupons and receipts. Payouts and refunds remain out of scope. Also subscribe to checkout.session.expired. See CORE-UPDATE.md for Azure Blob and SMTP settings.

## 6. Presentation fallback

Run `Build-Release.cmd` locally and use `Run-Local-Release.cmd` to present the full app from port 5080 if the cloud connection fails. Keep SQL Server running and use your existing private media. Test the backup before the discussion, not during it. Prepare screenshots and a recorded demo only with permission. Review source code and explain architecture, role guards, EF queries, progress and certificate rules; do not imply authorship or implementation of unbuilt features.

References: https://vercel.com/docs/routing/rewrites ; https://vercel.com/docs/frameworks/frontend/vite ; https://learn.microsoft.com/azure/app-service/tutorial-dotnetcore-sqldb-app ; https://learn.microsoft.com/azure/app-service/configure-common
