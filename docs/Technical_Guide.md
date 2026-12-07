# Technical guide

This is the single operational and implementation reference for the cleaned submission. Source behavior and integrations are unchanged. Historical documents and scripts have been retired from this repository. The existing presentation and report describe the same baseline, before the folder cleanup; references to prior filenames are historical. Proposed final fixes mentioned in the report are not installed in this baseline.

## Deployment runbook

## Deployment - current Somee presentation environment

Live application: https://eduhub-depi.somee.com

The current deployment is a reported working educational demo, not a production security certification. Azure App Service/Azure SQL and Vercel were considered but are not active hosts. React and ASP.NET Core are served from one HTTPS origin on Somee IIS. SQL Server is separately hosted on Somee; private media uses Backblaze B2. GitHub is a private source repository, not an automatic deployment pipeline.

## Architecture

Browser -> Somee IIS / ASP.NET Core 8 (React static build + JSON API) -> Somee SQL Server

ASP.NET Core -> Backblaze B2, Stripe sandbox, Gmail SMTP. The browser follows authorized signed media redirects and Stripe Checkout redirects. The signed Stripe webhook returns directly to the API.

## Deployment procedure (reference; do not redeploy just to update docs)

1. Build from the solution root. `dotnet restore EduHub.sln`; `dotnet build EduHub.sln -c Release`; in frontend use `npm ci` and `npm run build`. Validate separately before publishing. Use Node 24 as configured in CI.
2. Publish with `dotnet publish backend/EduHub.Web -c Release -r win-x86 --self-contained false -o <private-staging-directory>`. This RID matches the reported current 32-bit IIS pool; confirm if hosting changes.
3. Copy `frontend/dist` contents into the published `wwwroot`. Preserve a valid ASP.NET Core IIS `web.config`. Do not include development settings, secret-containing files, database backups, or arbitrary personal uploads in public file directories. Debug symbols are unnecessary for this demo deployment.
4. Configure environment variables privately in IIS; see the configuration section below. Use `ASPNETCORE_ENVIRONMENT=Production`, `Demo__Seed=false`, and HTTPS origins for payment/recovery. Keep actual private `web.config` outside Git (local `.local` is excluded).
5. Use the existing hosted database. Back up before schema changes. Do not overwrite hosted data with the old local backup. Fresh schema can be created by EF EnsureCreated; existing schema is not migrated automatically. The local upgrade SQL has a database-name guard for EduHub and must not be blindly executed against the hosted database.
6. Upload the prepared publish output via the hosting control panel, preserving private configuration and existing data. Check HTTPS and `/api/health`, then run the acceptance checklist when testing resumes.

## Actual configuration and limitations

- Somee hosted SQL TLS certificate-name mismatch was reported; `TrustServerCertificate=True` is a temporary workaround with encryption, not a certificate validation fix. Resolve with a valid matching certificate before production. Do not copy the workaround into a general security recommendation.
- Production cookies require HTTPS. The source pipeline does not call `UseHttpsRedirection`; HTTPS enforcement at the host or application remains pending. Use the explicit HTTPS link.
- FFmpeg is disabled on the hosted environment; local processing support remains. Media is uploaded directly to B2 there. Verify host upload limits and B2 CORS whenever origins change.
- Stripe uses a sandbox only, with a hosted signing secret distinct from the local CLI. Gmail SMTP settings were configured; end-to-end email receipt is still unverified.
- Do not expose real personal data, real payments, or default account passwords. Restrict access and rotate existing demo credentials before sharing. `Demo__Seed=false` does not change existing users' passwords.
- CI builds/tests/audits on push or pull request. CI does not deploy to Somee; current CI results have not been inspected here.


### Build a release after a team merge

From the repository root, run `powershell -ExecutionPolicy Bypass -File scripts/Deploy-Update.ps1 -LastDeployedCommit <verified-live-commit>`. The helper requires the private `.local/web.config`, a clean main branch, correct origin, and a known live baseline. Do not guess the live commit. It runs the explicit xUnit project and React build, validates the publish layout and writes a ZIP under `.local/deploy/`. It does not upload or run SQL. The existing IIS private configuration is deliberately excluded. Back up hosted files and database, then use the HTTPS Somee File Manager to stop the site, upload/overwrite the package, preserve private web.config, and restart. Verify health, catalog and authentication. If the update fails, restore the verified previous publish files; handle schema changes independently. Never restore the old local database over live data. Save the deployed commit in `.local/last-deployed.txt` only after successful checks. FTPS was rejected by the host; do not use unencrypted FTP with control-panel credentials.

## Integration configuration - current release

Keep credentials in .NET User Secrets for local Development or private hosting environment variables for Production. User Secrets are local development storage, not an encrypted production vault. A colon in a .NET key becomes a double underscore in an environment variable. Never paste values into chat, Git or documentation. The following is a key inventory, not live credentials.

| Component | Configuration keys | Current use |
|---|---|---|
| SQL Server | `ConnectionStrings:SqlServer` | Local Windows Authentication; hosted SQL login configured privately |
| Demo bootstrap | `Demo:Seed`, `Demo:Password` | False by default; enable only for isolated controlled demo setup with a unique password |
| Stripe | `Stripe:SecretKey`, `Stripe:WebhookSecret`, `Stripe:FrontendUrl` | Sandbox test mode; hosted HTTPS origin |
| Media provider | `Media:Provider`, `Media:StoragePath` | B2 for current hosted uploads; local and Azure alternatives |
| B2 | `Media:B2:Endpoint`, `Media:B2:Region`, `Media:B2:Bucket`, `Media:B2:KeyId`, `Media:B2:ApplicationKey` | Private bucket; scoped credentials; HTTPS S3-compatible endpoint |
| Azure alternative | `Media:AzureConnectionString`, `Media:AzureContainer` | Not active |
| Video | `Media:FfmpegPath` | Configured locally; blank on hosted environment |
| Recovery | `Recovery:FrontendUrl`, `Recovery:DevelopmentPickup`, `Recovery:SmtpHost`, `Recovery:SmtpPort`, `Recovery:SmtpUsername`, `Recovery:SmtpPassword`, `Recovery:From` | Gmail SMTP configured; hosted pickup false |
| Certificate | `Certificate:FontPath` | Optional installed Unicode font path; PDF uses iTextSharp.LGPLv2.Core |

## Stripe sandbox

`PaymentsController` uses HTTP calls to Stripe Checkout, not an installed Stripe SDK. The server calculates prices, supports 1-20 distinct published courses, optionally applies an active coupon (1-90%), and prevents duplicate owned/pending course purchases. Payments use EGP minor units. Free-only carts enroll without Stripe. Paid sessions create pending payment records and fulfillment requires a valid signed webhook. Code handles `checkout.session.completed` with paid status, and `checkout.session.expired`; other event types are acknowledged without fulfillment. The configured dashboard may subscribe to additional events, but that does not mean the application handles them. Local listener (if needed):

```powershell
stripe listen --events checkout.session.completed,checkout.session.expired --forward-to http://localhost:5080/api/payments/webhook
```

Use the corresponding private local signing secret; hosted endpoint is `https://eduhub-depi.somee.com/api/payments/webhook`. Never use real card details for demo payments.

## Backblaze B2

`MediaStorage` routes new uploads by provider, storing `b2:` or `azure:` prefixes for cloud objects. `BackblazeStorage` uses AWS SDK for S3 with explicit B2 credentials, a private bucket and HTTPS. GET URLs expire after 20 minutes. `MediaController` checks access before generating lesson URLs. CORS must permit the applicable browser origin; the reported hosted origin is the HTTPS Somee domain. Local legacy media is not automatically copied to B2. The tracked `demo.mp4` remains a local fallback. Do not expose a bucket-wide key or public bucket.

## Gmail and video

Recovery uses `SmtpClient` with configured sender/credentials; Gmail configuration used port 587 and an app password. Recovery tokens expire after 30 minutes. A generic success message is not proof of actual email delivery. Development pickup optionally writes .eml files under the system temp directory. Production should use real SMTP only. FFmpeg is optional: with a path it transcodes to H.264/AAC MP4 and can generate a cover, otherwise the validated file is stored as supplied. Encoding is synchronous with a single concurrent slot and a five-minute process timeout.

The tracked JSON example is a configuration reference only. Use User Secrets or private server environment variables, never a tracked JSON file, for real values.

## Feature scope and evidence

Status labels: **Source** means implementation is present in the supplied source, not a passed acceptance test. **Reported** means earlier project-owner build/deployment/demo evidence, not a new execution. **Pending** means verification or implementation remains incomplete.

| Area | Current scope | Evidence |
|---|---|---|
| Authentication | Identity cookie login/logout, Student registration, profile, change/reset password | Source; baseline demo reported |
| Authorization | Student/Instructor/Admin; controller role and service ownership checks | Source; full negative tests pending |
| Catalog | Search, category and level filters, published courses, instructor discovery | Source; baseline demo reported |
| Cart and favorites | Browser localStorage lists; server quotes and durable payment/enrollment records | Source; paid checkout reported |
| Checkout | 1-20 courses, coupons, EGP sandbox, paid webhook fulfillment, history/cancel/receipt | Source; online paid demo reported |
| Instructor | Course/section/lesson CRUD, reorder, upload, quiz authoring, announcements/Q&A | Source; baseline free-course workflow reported |
| Media | Private B2, Azure alternative, local provider; signed URLs; optional FFmpeg | Source; local and online playback reported; hosted FFmpeg disabled |
| Learning | Free enrollment, completion tracking, Choice/Boolean/Text quiz grading, notes, bookmarks | Source; baseline learning reported |
| Engagement | Questions/answers, announcements, notifications, review and helpful vote | Source; full verification pending |
| Certificates | Completion/pass rules, verification code, PDF, LinkedIn share dialog | Source; certificate demo reported; public names require consent |
| Admin | Approval, categories, stats, analytics, coupons, account disable/role change, non-admin password reset | Source; approval reported; additional Admin management pending |
| Email | SMTP recovery, 30-minute tokens, optional local pickup | Source; Gmail configured; delivery pending |
| CI | .NET build, xUnit, npm build and audit | Source; earlier 8 tests passed reported; current run unverified |

## Technology deviations and limitations

React/Vite replaces a traditional MVC Razor frontend; ASP.NET Core MVC controllers serve JSON. Somee replaces Azure hosting; Backblaze B2 replaces active Azure Blob storage (Azure code remains). No Vercel deployment. No real charges/payouts or full accounting/refund subsystem. Hosted video processing is disabled. No watch-time attestation, full security/accessibility audit, durable encoder queue or full acceptance verification. Cart and favorites remain browser-local. Admin role creation/promotion is not provided by the current account management endpoint. Payment handling is limited to paid completed and expired checkout events. Confirm official requirement compliance separately with the supervisor; this document does not claim all requirements are fulfilled.

## Code map for the discussion

| Folder/file | Responsibility |
|---|---|
| EduHub.Data/Entities.cs, FeatureEntities.cs | EF Core entities and relationships |
| EduHub.Data/Repository.cs | Repository and Unit of Work abstraction |
| EduHub.Services/LearningService.cs | Courses, enrollments, progress, quiz flow |
| EduHub.Services/CheckoutService.cs | Server-side pricing and discount Strategy |
| EduHub.Services/QuizGrading.cs | Question validation and grading |
| EduHub.Services/StudyService.cs | Notes, questions, announcements, progress Observer |
| EduHub.Web/Controllers | HTTP API, validation, roles, response codes |
| EduHub.Web/MediaStorage.cs | Local, Azure Blob or Backblaze B2 provider selection |
| EduHub.Web/BackblazeStorage.cs | S3-compatible private upload and 20-minute signed GET URL |
| EduHub.Web/Controllers/PasswordsController.cs | Identity reset/change and SMTP recovery |
| EduHub.Web/Seed.cs | EnsureCreated, Identity roles, optional demo seed |
| EduHub.Web/VideoProcessing.cs | Optional FFmpeg encoding and first-course cover generation |
| EduHub.Web/CertificatePdf.cs | Unicode PDF certificate from verified stored record |
| EduHub.Web/Program.cs | Dependency injection, authentication, CSRF, route setup |
| frontend/src/main.jsx | App entry and route definitions |
| frontend/src/common.jsx | Shared state and small reusable components |
| frontend/src/layout.jsx | Navigation and application layouts |
| frontend/src/pages/Catalog.jsx | Public course discovery, cart, favorites |
| frontend/src/pages/Account.jsx | Sign-in and password management |
| frontend/src/pages/Learning.jsx | Student classroom, quizzes, certificates, history |
| frontend/src/pages/Instructor.jsx | Instructor dashboard and course authoring |
| frontend/src/pages/Admin.jsx | Admin dashboard and user management |
| frontend/src/features | Dedicated interactive features, including VideoPlayer and BulkUpload |
| frontend/src/api.js | Same-origin API client and CSRF tokens |
| database/Upgrade-Features.sql | Additive upgrade of existing SQL Server schema |
| tests/EduHub.Tests | Unit and isolated repository tests |
| .github/workflows/ci.yml | Build/test/audit on push and pull request |

## Explain one request end to end
React calls an API endpoint with an auth cookie and CSRF token for writes. MVC controller checks role and input. Service checks ownership and business rules. Repository exposes EF Core queries; Unit of Work saves changes. The API returns JSON and React updates the view. Stripe payment fulfillment happens only after a signed webhook with a matching stored amount/currency/session; browser redirect alone cannot enroll the student. For a PDF certificate, the code resolves a stored verification record, formats a Unicode PDF, and downloads it. For uploaded videos, the application checks instructor ownership and draft status before optional transcoding and upload; playback checks enrollment or ownership before granting a short-lived Azure read SAS, B2 presigned URL, or local streaming.


## Important details from the final source

- `frontend/src/common.jsx` uses localStorage for cart/favorite lists; payment, enrollment, lesson progress and other durable records are persisted server-side.
- `PaymentsController.cs` uses Stripe HTTP requests and HMAC signature verification; it processes paid completed and expired Checkout events, not all Stripe event types. `CheckoutService` selects StandardPricing or DiscountPricing, and `Rules.Cents` rounds server prices.
- `StudyService.cs` checks enrollment or instructor ownership for posts; Student questions, Instructor answers/announcements, notification on announcement. `IProgressObserver` and `ProgressNotificationObserver` demonstrate a direct notification observer, not a distributed event bus.
- `QuizGrading.cs` grades Choice/Boolean/Text answers; text matching trims and ignores case rather than using AI grading.
- `AdminManagementController.cs` manages analytics, coupons and non-admin accounts. Admin promotion is explicitly refused by the current account action.
- `Program.cs` registers DI, Identity, EF, global antiforgery and password-related rate limiting; serves static frontend and API. It does not contain HTTPS-redirection middleware.
- `database/Upgrade-Features.sql` is additive with a transaction; `Seed.Initialize` does not migrate existing databases.

See [API.md](API_Documentation.md) for the controller route inventory and [ERD.md](../database/README.md) for the model. This source review is not an executed test.

## Validation record - 5 December 2026

## Reported earlier execution (before final directory organization)

- .NET build and 8 automated test cases passed; frontend build completed; npm audit reported zero vulnerabilities at that time. These are historical results, not a guarantee of current dependency safety.
- Local free enrollment, lesson completion, quiz/certificate and instructor/admin approval flow were reported exercised.
- The Somee HTTPS health endpoint returned HTTP 200. It is liveness only.
- B2 upload/playback and online Stripe sandbox paid course purchase were reported successful; payment history showed Paid. No real charge is implied.
- Gmail SMTP settings configured and recovery form returned a generic response. Actual receipt/reset end to end was not established.
- The initial GitHub push succeeded with 87 files; README update was pushed afterward. Known-secret matching checks found no matches; not a comprehensive security audit.

## Current review

The uploaded Git archive was statically inspected to update documentation, including controller routes, EF entities and configuration, frontend client/state, storage and payment implementations. No fresh .NET build, npm build, SQL execution, CI run, SMTP test, website interaction or full regression was performed during this documentation review. The reorganized directory has not yet been rebuilt. Existing local/hosted data and deployment were not modified.

Use [Test Plan](../tests/Test_Plan.csv) for outstanding acceptance checks when testing resumes. Before public sharing, rotate any known demo passwords, enforce HTTPS, resolve SQL certificate validation, restrict access and review personal data/secret exposure. Keep payment sandbox-only.

## Acceptance checklist - deferred testing

Do not treat source inspection as a passed test. Record date, environment, expected/actual result and evidence when the team resumes testing. Use isolated demo accounts and non-personal sample data; do not overwrite the hosted database.

| Scenario | Expected result | Current evidence |
|---|---|---|
| Rebuild reorganized root | .NET/npm build and tests succeed | Pending; earlier 8 tests passed |
| Registration/login/logout | Valid account accepted, invalid rejected | Baseline reported |
| Role/ownership attacks | Unauthorized role or another instructor denied | Pending |
| Admin account controls | Only non-admin Student/Instructor changes; reauthentication | Pending |
| Admin reset/change | Valid reauth, old password invalidated | Pending |
| Password recovery | Real email delivered, reset token expires and cannot be reused | Pending |
| Course authoring/approval | Draft -> Pending -> Published with correct roles | Baseline reported |
| Reorder/bulk upload | Correct order, invalid media rejected | Pending |
| Private B2 access | Anonymous bucket read denied; authorized playback works | Playback reported; negative test pending |
| Local FFmpeg | MP4 output and cover when configured | Local upload reported; verify output |
| Hosted FFmpeg | Currently disabled; direct validated upload | Known limitation |
| Multi-course coupon | Correct server total, no duplicates | Pending |
| Stripe sandbox | Paid completion enrolls; expiration/cancel behavior correct | Paid demo reported; other paths pending |
| Invalid/replayed webhook | Bad signatures rejected, no duplicate enrollment | Pending |
| Quiz types | Correct server grading, no leaked answer key | Baseline quiz reported; all types pending |
| Notes/bookmarks/Q&A | Data persists, correct access and notification | Pending |
| Certificate PDF | Correct student/course, rendering and verification | Demo reported; full rendering/privacy pending |
| Reviews/analytics | Votes and analytics match database records | Pending |
| Somee HTTPS | HTTPS enforced; auth cookies work; cert validation correct | HTTPS liveness reported; hardening pending |

Release blockers for production: default credentials, HTTPS enforcement, SQL TLS certificate validation, full regression/security/privacy review, SMTP delivery, and hosted operational limits. This is a training demo, not a production-ready claim.
