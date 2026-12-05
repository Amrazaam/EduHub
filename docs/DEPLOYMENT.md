# Deployment - current Somee presentation environment

Live application: https://eduhub-depi.somee.com

The current deployment is a reported working educational demo, not a production security certification. Azure App Service/Azure SQL and Vercel were considered but are not active hosts. React and ASP.NET Core are served from one HTTPS origin on Somee IIS. SQL Server is separately hosted on Somee; private media uses Backblaze B2. GitHub is a private source repository, not an automatic deployment pipeline.

## Architecture

Browser -> Somee IIS / ASP.NET Core 8 (React static build + JSON API) -> Somee SQL Server

ASP.NET Core -> Backblaze B2, Stripe sandbox, Gmail SMTP. The browser follows authorized signed media redirects and Stripe Checkout redirects. The signed Stripe webhook returns directly to the API.

## Deployment procedure (reference; do not redeploy just to update docs)

1. Build from the solution root. `dotnet restore EduHub.sln`; `dotnet build EduHub.sln -c Release`; in frontend use `npm ci` and `npm run build`. Validate separately before publishing. Use Node 24 as configured in CI.
2. Publish with `dotnet publish backend/EduHub.Web -c Release -r win-x86 --self-contained false -o <private-staging-directory>`. This RID matches the reported current 32-bit IIS pool; confirm if hosting changes.
3. Copy `frontend/dist` contents into the published `wwwroot`. Preserve a valid ASP.NET Core IIS `web.config`. Do not include development settings, secret-containing files, database backups, or arbitrary personal uploads in public file directories. Debug symbols are unnecessary for this demo deployment.
4. Configure environment variables privately in IIS; see [FINAL-INTEGRATIONS.md](FINAL-INTEGRATIONS.md). Use `ASPNETCORE_ENVIRONMENT=Production`, `Demo__Seed=false`, and HTTPS origins for payment/recovery. Keep actual private `web.config` outside Git (local `.local` is excluded).
5. Use the existing hosted database. Back up before schema changes. Do not overwrite hosted data with the old local backup. Fresh schema can be created by EF EnsureCreated; existing schema is not migrated automatically. The local upgrade SQL has a database-name guard for EduHub and must not be blindly executed against the hosted database.
6. Upload the prepared publish output via the hosting control panel, preserving private configuration and existing data. Check HTTPS and `/api/health`, then run the acceptance checklist when testing resumes.

## Actual configuration and limitations

- Somee hosted SQL TLS certificate-name mismatch was reported; `TrustServerCertificate=True` is a temporary workaround with encryption, not a certificate validation fix. Resolve with a valid matching certificate before production. Do not copy the workaround into a general security recommendation.
- Production cookies require HTTPS. The source pipeline does not call `UseHttpsRedirection`; HTTPS enforcement at the host or application remains pending. Use the explicit HTTPS link.
- FFmpeg is disabled on the hosted environment; local processing support remains. Media is uploaded directly to B2 there. Verify host upload limits and B2 CORS whenever origins change.
- Stripe uses a sandbox only, with a hosted signing secret distinct from the local CLI. Gmail SMTP settings were configured; end-to-end email receipt is still unverified.
- Do not expose real personal data, real payments, or default account passwords. Restrict access and rotate existing demo credentials before sharing. `Demo__Seed=false` does not change existing users' passwords.
- CI builds/tests/audits on push or pull request. CI does not deploy to Somee; current CI results have not been inspected here.

Historical alternatives: `Configure-Vercel.ps1`, `frontend/vercel.example.json`, and `Azure-AppSettings.example.json` remain reference files, not the active deployment instructions.
