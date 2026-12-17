# Attendance Monitoring System: Proof of Concept

This is the proof of concept for my Software Architecture and Design portfolio. It covers signing in, registering attendance with the tutor's rotating code (FR02) and viewing attendance by module (FR03), and it is tested against NFR02 (performance) and NFR05 (accessibility).

It is a modular monolith: an ASP.NET Core API and a background worker share four modules, with a React and TypeScript front end, PostgreSQL, and Keycloak standing in for the university sign-in. Docker is part of the production design only; here everything runs as local processes on Windows.

## Folders

| Folder | What it holds |
| --- | --- |
| `backend/AttendanceMonitoring.Api` | API |
| `backend/AttendanceMonitoring.Worker` | Background worker (runs `SessionLifecycleJob`) |
| `backend/Modules` | The four modules: Identity & Access, Academic Structure, Attendance, Analytics & Reporting |
| `frontend` | React + TypeScript web app |
| `tests/AttendanceMonitoring.Tests` | xUnit tests |
| `frontend/e2e` | Playwright tests with axe |
| `tests/load` | k6 load test |

## You will need

- .NET SDK 10
- Node.js 24
- PostgreSQL running on port 5432
- Java 21 (for Keycloak)

## First-time setup

Save your PostgreSQL connection string once (replace `YOUR_PASSWORD`):

```powershell
dotnet user-secrets set "ConnectionStrings:AttendanceDb" "Host=localhost;Port=5432;Database=attendance_poc;Username=postgres;Password=YOUR_PASSWORD" --project backend/AttendanceMonitoring.Api
```

Everything else is done on the first run: Keycloak is downloaded into the `.tools` folder, the front end packages are installed, and the database is created and filled with test data. The test users' password is saved in `.tools\poc-secrets.json`, which is never committed.

## Run

```powershell
scripts\start-poc.ps1
```

Wait about 20 seconds for Keycloak, then open http://localhost:5173.

To stop everything, run `scripts\stop-poc.ps1`. To start again with fresh test data, run `scripts\reset-poc.ps1`.

## Test accounts

| Username | Who |
| --- | --- |
| s1000001 | Amira Khan, student |
| s1000002 | Ben Taylor, student |
| s1000003 | Chloe Evans, student with a Learning Contract (extra time) |
| e2000001 | Dr Sam Patel, tutor |
| e2000002 | Lee Morgan, tutor with no classes |

All the test accounts share one password, which is created on the first run. To find it, open `.tools\poc-secrets.json` and copy the `testUserPassword` value. The same file holds `keycloakAdminPassword`, for the Keycloak admin console at http://localhost:8180 (username `admin`).

Use a private window to be signed in as a student and a tutor at the same time.

## Tests

```powershell
dotnet test AttendanceMonitoring.slnx
```

With the PoC running, the browser and accessibility tests:

```powershell
cd frontend; npx playwright test
```

and the k6 load test for NFR02 (from the project folder):

```powershell
powershell -ExecutionPolicy Bypass -File tests\load\run-register-peak.ps1
```
