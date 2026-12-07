# EduHub | Online Learning Platform

DEPI Full Stack .NET project. EduHub is an Arabic RTL learning platform for students, instructors and administrators, with course discovery, video lessons, progress, assessments, sandbox payments and certificates.

**Live demo:** https://eduhub-depi.somee.com  
**Repository:** https://github.com/Amrazaam/EduHub

## Submission files

| Requirement | Location |
|---|---|
| Full source code | `backend/`, `frontend/` |
| Database scripts and design | [database/](database/) · [ERD](database/ERD.pdf) |
| Project documentation | [Project Documentation PDF](docs/Project_Documentation.pdf) |
| API documentation | [API reference](docs/API_Documentation.md) |
| Setup and execution | This README |
| Presentation | [PowerPoint](docs/Presentation.pptx) |
| Supporting design and validation | [UML](docs/UML_Diagrams.pdf), [Infographic](docs/Infographic.png), [Test plan](tests/Test_Plan.csv) |
| Implementation and hosting guide | [Technical guide](docs/Technical_Guide.md) |

## Features and architecture

- Student: register/login, search courses, free/paid enrollment, browser-local cart and favorites, lessons, progress, quizzes, notes/bookmarks, Q&A, reviews, purchase history, receipts and certificates.
- Instructor: draft and manage courses, sections, lessons, quizzes, upload/reorder content, submit for approval, announcements and Q&A.
- Admin: approve courses, manage categories, coupons, permitted Student/Instructor accounts and analytics.

React + Vite (JavaScript, CSS) → ASP.NET Core 8 MVC JSON controllers (`EduHub.Web`) → business services (`EduHub.Services`) → EF Core repositories/Unit of Work (`EduHub.Data`) → Microsoft SQL Server. ASP.NET Core Identity provides cookie-based authentication and roles. The service layer includes pricing Strategy and progress Observer examples. Video.js handles playback. Backblaze B2 (AWS S3 SDK) is the current private media provider; Azure Blob and local providers remain supported in code. Stripe is test mode only. Gmail SMTP supports recovery; FFmpeg is optional; certificates use iTextSharp.LGPLv2.Core. Somee/IIS hosts the combined React and API application. GitHub Actions handles CI, not automatic production deployment.

## Folder structure

```text
EduHub/
  backend/         .NET projects: Data, Services, Web
  frontend/        React source, assets, npm manifests
  database/        SQL scripts, ERD and schema notes
  docs/            Submission report, API, presentation, UML, infographic and guide
  tests/           xUnit project and acceptance test plan
  scripts/         Local startup, local database upgrade, release packaging
  .github/         CI workflow
  EduHub.sln       Backend solution
  README.md        Setup and submission index
  .gitignore       Private and generated file exclusions
```

## Run locally on Windows

Requirements: Git; .NET 8 SDK (or compatible newer SDK with .NET 8 and ASP.NET Core 8 runtimes); Node.js 24 as used in CI; SQL Server and optionally SSMS/Visual Studio. The default connection uses Windows Authentication to `localhost`, database `EduHub`. Adjust `ConnectionStrings:SqlServer` privately for your own instance. Do not use the hosted database for local experiments.

1. Clone the repository (access required if private) and open its root.
2. For a fresh isolated database, EF EnsureCreated can create the current schema on first startup. For an existing database, confirm the schema before running. Never run the base script over an existing database. See [database guide](database/README.md).
3. The tracked `Demo:Seed` flag is false. For a new isolated demonstration database only, set a unique private bootstrap password and enable seeding in Development using User Secrets. In PowerShell at the repository root:

```powershell
$privatePassword = Read-Host 'Enter a unique demo password' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($privatePassword)
try {
    @{ 'Demo:Seed' = $true; 'Demo:Password' = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) } | ConvertTo-Json -Compress | dotnet user-secrets set --project backend/EduHub.Web
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    $privatePassword.Dispose()
}
```

Start once to create demo accounts and content, then disable seeding: `dotnet user-secrets set Demo:Seed false --project backend/EduHub.Web`. Seeding does not reset existing accounts. Never enable this flag on the live database. See [technical guide](docs/Technical_Guide.md) for private integration keys.

4. Double-click `scripts/Start-EduHub.cmd` or run manually:

```powershell
dotnet restore EduHub.sln
dotnet build EduHub.sln
dotnet run --project backend/EduHub.Web --no-build --urls http://localhost:5080
```

In a second terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Open http://127.0.0.1:5173/ and http://localhost:5080/api/health. The health endpoint checks app liveness only; also check the catalog and authenticated flows. To stop local development, press Ctrl+C in each server terminal. Existing local uploads and private configuration are not shipped in Git.

## Build and test

From the root:

```powershell
dotnet build EduHub.sln -c Release
dotnet test tests/EduHub.Tests/EduHub.Tests.csproj -c Release
cd frontend
npm ci
npm run build
npm audit --audit-level=high
```

The xUnit project is separate from the solution. Eight tests passed in an earlier reported run; the cleaned repository has not been rebuilt here. Record fresh test evidence in `tests/Test_Plan.csv`.

## Team updates and deployment

Use feature branches and pull requests; review/merge into main, then package the release with `scripts/Deploy-Update.ps1`. See the [technical guide](docs/Technical_Guide.md) for the exact parameters, backups, HTTPS upload, rollback and schema precautions. Do not overwrite live SQL data or private IIS settings. The helper prepares a package, not an automatic deployment.

## Security and known limitations

Keep `.local`, User Secrets, production configuration, database backups and personal uploads outside Git. Rotate default demo credentials before wider sharing. Use HTTPS. Somee certificate validation for hosted SQL, end-to-end SMTP delivery, hosted FFmpeg, additional administrator creation and full regression/security testing remain pending. The checkout handles paid completed and expired sessions; other events are not fulfilled. This is a training demo, not a production security claim. Previous report/presentation diagrams describe the same application before this folder cleanup; old paths and proposed patch references are historical, not extra files required to run the project. The proposed final fixes were not applied by this cleanup.

The repository can remain private if reviewers are invited; do not make it public before reviewing Git history for credentials and personal data. Add actual team names and evaluation details to the official report before final submission.
