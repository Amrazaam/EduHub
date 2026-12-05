# Start here - final repository

Current local root: `D:/ProjectDEPI/EduHub`. Private repository: https://github.com/Amrazaam/EduHub. Hosted demo: https://eduhub-depi.somee.com.

## Orientation

- [README](../README.md): overview and setup.
- [FEATURES](FEATURES.md): implemented scope, evidence and deviations.
- [FINAL-CODE-MAP](FINAL-CODE-MAP.md): code responsibilities and request flows.
- [API](API.md) and [ERD](ERD.md): actual source routes and database design.
- [FINAL-INTEGRATIONS](FINAL-INTEGRATIONS.md) and [DEPLOYMENT](DEPLOYMENT.md): current configuration and hosting.
- [FINAL-VALIDATION](FINAL-VALIDATION.md) and [FINAL-CHECKLIST](FINAL-CHECKLIST.md): evidence and remaining tests.

## Local startup reference (not executed in this review)

Install .NET 8-compatible SDK/runtime, Node 24 (CI version), SQL Server and Git. The existing local SQL Server database is EduHub; do not recreate or overwrite it. Confirm the connection string and required local configuration. `Demo:Seed` is false in tracked appsettings. If using a new isolated demo database, set a unique private bootstrap password and seed flag, start once, then turn seed off. Do not enable demo seeding on the existing hosted database. Local legacy uploads are not included in Git; recover privately if needed. User Secrets for the project remain outside the repository.

From the root: `dotnet restore EduHub.sln`, `dotnet build EduHub.sln`, then `dotnet run --project backend/EduHub.Web --urls http://localhost:5080`. In a second terminal: `cd frontend`, `npm ci`, `npm run dev`. Use the Vite URL consistently (port 5173). For local integrated demo, `Build-Release.cmd` and `Run-Local-Release.cmd` are available; these are not the current Somee publish procedure.

Historical update notes and Azure/Vercel templates remain for reference. Do not run installation/update scripts from previous releases over the final source. Do not include `.local` or private data in Git. The only intended Git working directory is the existing project root.
