# EduHub — Online Learning Platform

A full-stack DEPI learning-platform project. React + Vite frontend, ASP.NET Core MVC JSON controllers, ASP.NET Core Identity, EF Core and Microsoft SQL Server. The Arabic RTL interface uses English EduHub branding and the Tajawal web font (system fallback when offline), with an independent design inspired by the supplied Figma and EdNuva public course/teacher discovery flow, with functional controls and data-driven course statistics. The previous local version was built and exercised by the project owner: registration/login, free enrollment, lesson completion, quiz, certificate, instructor content/upload, and admin approval. This revision has not been rebuilt or run on .NET/SQL Server in the authoring environment.

## Run locally on Windows

1. Install .NET 8 SDK (or a compatible newer SDK and .NET 8/ASP.NET 8 runtime), Node.js 22 LTS or a compatible version, SQL Server and SSMS. Use the existing SQL Server; the default here is `localhost` with Windows Authentication.
2. Open `backend/EduHub.Web/appsettings.json` and confirm `ConnectionStrings:SqlServer` matches your instance. **Do not create a second database or run the schema script over an existing database.** EF creates a new database if it does not exist. The existing database is not deleted by this revision.
3. Double-click `Start-EduHub.cmd` or use the commands below from the project root.

Backend:

```cmd
dotnet restore EduHub.sln
dotnet build EduHub.sln
dotnet run --project backend/EduHub.Web --no-build --urls http://localhost:5080
```

Frontend (second terminal):

```cmd
cd frontend
npm install
npm run dev
```

Open `http://127.0.0.1:5173/`. Verify `http://localhost:5080/api/health` and `/api/courses`. Keep both terminals open. Use one frontend hostname consistently.

### Local accounts

The Development environment seeds the following accounts if missing. Password: `EduHub@2026`. These are local demonstration accounts only. Do not reuse these credentials in a publicly accessible database.

| Role | Email |
|---|---|
| Student | student@eduhub.demo |
| Instructor | instructor@eduhub.demo |
| Admin | admin@eduhub.demo |

### Existing local data

Keep your existing SQL Server database and private App_Data/media directory. Do not translate or reset course titles; they are user data. For the smallest update, copy the frontend patch files into the current working project.

### Single-server local backup for the presentation

Stop the running backend and frontend. Run `Build-Release.cmd`, then `Run-Local-Release.cmd`. This builds React into the .NET static site and serves frontend/API on `http://localhost:5080`. It points media storage at the existing project's original App_Data/media folder. It needs the local database service. Do not expose this development setup publicly.

## Deploy

Read [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) before uploading. Vercel hosts the React app; a separately hosted ASP.NET Core service and SQL Server are required. A public deployment cannot use your laptop's `localhost` database. The package includes a Vercel rewrite template, not a live deployment. Never commit Stripe keys, database passwords, personal uploads or a database backup. Public deployment must use HTTPS, non-default credentials and restricted access as appropriate.

## Scope

[Feature status and gaps](docs/FEATURES.md) · [API](docs/API.md) · [ERD](docs/ERD.md) · [Regression checklist](docs/RELEASE-CHECKLIST.md)

Checkout is Stripe test mode only and returns an unavailable message when test checkout is not configured. There are no live charges or real payouts. Azure Blob storage and other advanced requirements are not implemented. Media is stored privately on the backend filesystem; for hosted uploads, configure a persistent directory. Password reset/email is not connected. Browser-local wishlist/cart and single-course checkout are intentional MVP limitations. Public certificates contain names, course and issue dates; use consented demo data.
