# Attendance Monitoring System – Proof of Concept

Proof of concept for the Attendance Monitoring System designed in my Software Architecture and Design portfolio. It follows the portfolio's Technology Stack (Table 2), ADRs and the module names in Figure 3. Docker is part of the production design but is not used in the PoC.

## Structure

| Folder | Purpose |
| --- | --- |
| `backend/AttendanceMonitoring.Api` | ASP.NET Core Web API (modular monolith host) |
| `backend/AttendanceMonitoring.Worker` | Background Worker host |
| `backend/Modules/AttendanceMonitoring.IdentityAccess` | Identity & Access module |
| `backend/Modules/AttendanceMonitoring.AcademicStructure` | Academic Structure module |
| `backend/Modules/AttendanceMonitoring.Attendance` | Attendance module |
| `backend/Modules/AttendanceMonitoring.AnalyticsReporting` | Analytics & Reporting module |
| `frontend` | React + TypeScript single-page app (Vite) |
| `tests/AttendanceMonitoring.Tests` | xUnit unit and integration tests |
| `frontend/e2e` | Playwright journeys with axe accessibility checks |
| `tests/load` | k6 load test for NFR02 (Register peak) |

Module references are one-way (no cycles): Academic Structure ← Identity & Access ← Attendance ← Analytics & Reporting. The API and the Worker reference all the modules they host; the Worker runs only `SessionLifecycleJob`.

## Requirements

- .NET SDK 10.0.400 or later (pinned in `global.json` with `latestFeature`; the VS Code C# Dev Kit needs 10.0.400+)
- Node.js 24 and npm 11
- PostgreSQL 18 running locally on port 5432 (no Docker in the PoC)
- Java 21 for Keycloak (`winget install Microsoft.OpenJDK.21`); Keycloak itself is downloaded by `scripts/setup-keycloak.ps1`

## Database setup (once)

The PoC uses one PostgreSQL database, `attendance_poc`, with one schema per data-owning module (ADR02, Figure 9): `identity`, `academic` and `attendance`. Analytics & Reporting owns no tables.

1. Store the connection string in user-secrets (kept outside the repository). Replace `YOUR_PASSWORD` with your local postgres password:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:AttendanceDb" "Host=localhost;Port=5432;Database=attendance_poc;Username=postgres;Password=YOUR_PASSWORD" --project backend/AttendanceMonitoring.Api
   ```

2. Start the API once (see below). In Development it creates the database if needed, applies each module's migrations and loads the seed data in `backend/AttendanceMonitoring.Api/Database/seed-development.sql` (development seed only: 3 modules with five past weeks of history each, a Software Architecture and Design practical always in progress, a Management of IT Systems lecture starting when it ends, the next practical tomorrow, 3 students, 2 tutors). The seed can be run again safely.

To add a migration later, run `dotnet tool restore` once, then (example for the Attendance module):

```powershell
dotnet ef migrations add <Name> --project backend/Modules/AttendanceMonitoring.Attendance --startup-project backend/AttendanceMonitoring.Api --context AttendanceDbContext --output-dir Data/Migrations
```

## Sign-in (once)

Keycloak stands in for the University Identity Provider (ADR04). It runs from its zip on **port 8180** (8080 is often taken).

```powershell
scripts\setup-keycloak.ps1
```

This downloads Keycloak 26.8.3 into the git-ignored `.tools` folder, checks its SHA-1, and creates `.tools\poc-secrets.json` with a random Keycloak admin password and one random password shared by the test users. Open that file to see them; they are never committed.

| Username | Name | Role |
| --- | --- | --- |
| s1000001 | Amira Khan | Student |
| s1000002 | Ben Taylor | Student |
| s1000003 | Chloe Evans | Student (Learning Contract: 2 extra steps) |
| e2000001 | Dr Sam Patel | Tutor of the three seeded modules |
| e2000002 | Lee Morgan | Tutor with no sessions (for access-refused tests) |

## Run

```powershell
scripts\start-poc.ps1
```

This builds the backend and opens four windows: Keycloak (8180), API (5227), Background Worker, and the web front end (5173). Give Keycloak about 20 seconds, then open http://localhost:5173. Close any other run of the API first, because the build cannot replace files it is using.

```powershell
scripts\stop-poc.ps1
```

```powershell
scripts\reset-poc.ps1
```

Reset stops everything, drops the `attendance_poc` database (the API recreates and re-seeds it on its next start) and re-imports the Keycloak realm. Local passwords are kept.

The front end is a plain test page, not the final interface. Tokens are kept in memory only, so reloading the page signs you out of the page (signing in again is one click while the Keycloak session lasts). To be a student and a tutor at the same time, use a normal window for one and a private window for the other.

## Test

```powershell
dotnet test AttendanceMonitoring.slnx
```

Unit tests cover the attendance summary rules and the rotating code (RFC 6238 test vectors, expiry, extra steps). Integration tests run against the real PostgreSQL database: constraints, access (401/403), `SessionLifecycleJob`, every registration outcome, the 429 limit, concurrent requests, error responses and logging. They create their own module and session and remove them afterwards.

Browser journeys with axe accessibility checks (the PoC must be running on 5173):

```powershell
cd frontend; npx playwright test
```

NFR02 load test with k6 (the PoC must be running; see [tests/load/README.md](tests/load/README.md)):

```powershell
powershell -ExecutionPolicy Bypass -File tests\load\run-register-peak.ps1
```

## Configuration

`backend/AttendanceMonitoring.Api/appsettings.Example.json` shows the settings the API expects. The connection string is kept in `dotnet user-secrets` (shared by the API and the Worker) and is never committed. The code secrets are encrypted with ASP.NET Core Data Protection; its key ring is in the git-ignored `.tools/data-protection-keys`. `frontend/.env.example` shows the optional addresses for the front end.
