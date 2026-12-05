# EduHub - Online Learning Management System

## Project Overview

EduHub is a full-stack Learning Management System (LMS)
developed as a Digital Egypt Pioneers Initiative (DEPI)
Full Stack .NET project.

The platform provides an Arabic RTL learning experience
and connects students, instructors, and administrators
through a unified web application.

## Live Application

https://eduhub-depi.somee.com

## User Roles

### Student
- Registration, authentication and profile management.
- Browse, search and discover courses.
- Course enrollment and browser-local shopping cart/favorites.
- Free and paid courses.
- Stripe test-mode checkout.
- Purchase history and receipts.
- Video lessons and progress tracking.
- Quizzes and assessments.
- Notes, bookmarks and course discussions.
- Course ratings and reviews.
- PDF certificates and certificate verification.

### Instructor
- Create and manage courses.
- Manage sections, lessons and educational content.
- Upload videos and course materials.
- Bulk content uploads.
- Create and manage quizzes.
- Manage announcements and discussions.
- Monitor course activity.

### Administrator
- Manage users and platform roles.
- Review and approve courses.
- Manage platform content.
- Monitor platform statistics and activity.
- Manage administrative operations.

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | React, Vite, JavaScript, CSS |
| Backend | ASP.NET Core 8 Web API |
| Programming Language | C# |
| Database | Microsoft SQL Server 2022 |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Payments | Stripe Checkout - Test Mode |
| Cloud Storage | Backblaze B2 |
| Storage SDK | AWS SDK for S3 |
| Email | Gmail SMTP |
| Video Processing | FFmpeg |
| Video Player | Video.js |
| Testing | xUnit |
| Hosting | Somee, IIS |
| Version Control | Git and GitHub |
| CI Configuration | GitHub Actions |

## Software Architecture

The backend follows a layered N-Tier architecture:

1. Presentation / API Layer - EduHub.Web
2. Business Logic Layer - EduHub.Services
3. Data Access Layer - EduHub.Data
4. Database Layer - SQL Server

The React frontend communicates with the backend
through HTTP JSON APIs.

The project uses Repository, Unit of Work,
Dependency Injection and Strategy concepts.

## Project Structure

    EduHub/
    |
    |-- backend/
    |   |-- EduHub.Data/
    |   |-- EduHub.Services/
    |   |-- EduHub.Web/
    |
    |-- frontend/
    |   |-- public/
    |   |-- src/
    |       |-- pages/
    |       |-- features/
    |
    |-- database/
    |   |-- EduHub_SQLServer.sql
    |   |-- Upgrade-Features.sql
    |
    |-- tests/
    |   |-- EduHub.Tests/
    |
    |-- docs/
    |-- .github/workflows/
    |-- EduHub.sln
    |-- README.md
    |-- .gitignore

## Database

Microsoft SQL Server stores users, courses, sections,
lessons, enrollments, progress, quizzes, purchases,
reviews, certificates and other platform records.

The database directory contains SQL schema and
database upgrade scripts.

Do not execute database creation or upgrade scripts
against an existing database without reviewing them
and creating a verified backup.

Private database backups are not included in GitHub.

## External Integrations

### Stripe

Handles test-mode online payments using Stripe Checkout
and webhook-based payment confirmation.

No real payments or instructor payouts are enabled.

### Backblaze B2

Stores educational media in a private cloud bucket.
The backend uses authorized, time-limited signed URLs
to provide access to protected media.

### Gmail SMTP

Provides email delivery for password recovery.
SMTP credentials must be configured separately.

### FFmpeg

Supports video compression and thumbnail generation
when configured in a compatible execution environment.

### Somee

Hosts the published ASP.NET Core application,
React production frontend and SQL Server database.

The published application uses a same-origin
frontend and backend deployment.

## Local Development

### Prerequisites

- Visual Studio 2022 or Visual Studio Code
- .NET 8 SDK or compatible newer SDK
- .NET 8 and ASP.NET Core 8 runtimes
- Node.js 24 (CI version) or compatible version
- Microsoft SQL Server
- SQL Server Management Studio
- Git

### 1. Clone the Repository

    git clone https://github.com/Amrazaam/EduHub.git
    cd EduHub

Repository access is required while it is private.

### 2. Configure the Database

Review the SQL Server connection string in:

    backend/EduHub.Web/appsettings.json

Configure development settings and external
integration credentials using .NET User Secrets.
The tracked Demo:Seed flag is false. Use unique private bootstrap
credentials only for a new isolated demo database; do not reset
existing accounts or enable seeding on the hosted database.

### 3. Run the Backend

    dotnet restore EduHub.sln
    dotnet build EduHub.sln
    dotnet run --project backend/EduHub.Web --urls http://localhost:5080

Backend URL:

    http://localhost:5080

Health endpoint:

    http://localhost:5080/api/health

### 4. Run the Frontend

Open a second terminal:

    cd frontend
    npm ci
    npm run dev

Frontend URL:

    http://localhost:5173

Use a consistent frontend hostname during development.

### 5. Run Automated Tests

    dotnet test EduHub.sln

## Security and Configuration

Never commit:

- Database passwords or private backups.
- Stripe secret keys and webhook secrets.
- Backblaze application keys.
- SMTP credentials.
- Private deployment configuration.
- Personal user data and private media uploads.

Use environment variables or .NET User Secrets
for sensitive configuration.

Configure non-default account passwords before
allowing public access.

## Documentation

- [API Documentation](docs/API.md)
- [Entity Relationship Diagram](docs/ERD.md)
- [Feature Documentation](docs/FEATURES.md)
- [Deployment Documentation](docs/DEPLOYMENT.md)
- [Source Code Map](docs/FINAL-CODE-MAP.md)
- [Integration Documentation](docs/FINAL-INTEGRATIONS.md)
- [Validation Documentation](docs/FINAL-VALIDATION.md)
- [Final Checklist](docs/FINAL-CHECKLIST.md)

[Start here](docs/FINAL-START-HERE.md) for the current documentation.
Historical documents are labelled and remain for reference.

## Current Project Status

- Backend and frontend implemented.
- SQL Server database configured.
- Application deployed online.
- Backblaze B2 integration configured.
- Stripe test-mode checkout configured and exercised.
- Gmail SMTP integration configured.
- Source code uploaded to GitHub.
- Previous automated test run: 8 tests passed.

## Current Limitations

- Payments operate in Stripe test mode only.
- Azure and Vercel are not the active hosting services.
- FFmpeg processing is not enabled on the hosted server.
- End-to-end password recovery email delivery requires
  final verification.
- Additional administrator management is pending.
- Cart and favorites remain browser-local; purchases and enrollments
  are persisted on the server.
- The webhook handles paid completed and expired sessions only.
- HTTPS enforcement and hosted SQL certificate validation remain pending.
- Full regression testing and production security
  hardening remain pending.
- Production configuration and private database
  backups must be provided separately.
- The reorganized source directory has not yet been
  rebuilt and fully regression-tested.

## Development Team

Developed as a DEPI Full Stack .NET training project.

## Project Purpose

Educational and demonstration purposes.
