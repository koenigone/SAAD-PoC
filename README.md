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
| `tests/AttendanceMonitoring.Tests` | xUnit tests (k6 and Playwright tests are added later under `tests/`) |

Module references are one-way (no cycles): Academic Structure ← Identity & Access ← Attendance ← Analytics & Reporting. The API references all four modules and the Worker references Attendance and Academic Structure.

## Requirements

- .NET SDK 10.0.301 (pinned in `global.json`)
- Node.js 24 and npm 11
- PostgreSQL 18 (needed from the database step onwards)

## Run

Start the API (terminal 1):

```powershell
dotnet run --project backend/AttendanceMonitoring.Api --launch-profile http
```

Start the frontend (terminal 2):

```powershell
cd frontend
npm install
npm run dev
```

Open http://localhost:5173. The page shows **API status: Healthy** when the frontend can reach the API (`GET http://localhost:5227/health`).

Stop either one with `Ctrl+C` in its terminal.

## Test

```powershell
dotnet test AttendanceMonitoring.slnx
```

## Configuration

`backend/AttendanceMonitoring.Api/appsettings.Example.json` shows the settings the API expects. Secrets such as the database password are stored with `dotnet user-secrets` and are never committed. `frontend/.env.example` shows the optional API address for the frontend.
