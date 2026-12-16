# NFR02 load test (k6)

`register-peak.js` checks NFR02: 95% of requests answered within 2 seconds, reports within 5 seconds.

**The scenario:** a cohort of 200 students registers for the same class within one minute (the 9 AM peak). Each student:

1. opens Register (`GET /attendance/open`);
2. types the code from the tutor's screen for 2 to 5 seconds;
3. registers (`POST /attendance`);
4. opens My attendance (`GET /me/modules/{id}/attendance`, the report).

Every virtual user is a different student, so the limit of five registrations a minute per student stays on and is not hit. Students sign in through the real Keycloak login page with PKCE, as the web app does.

The tutor-code request each student makes to get the current code is tagged `tutor-code` and is not counted in the targets. Sign-in and a three-request warm-up are not counted either.

## How to run

1. Install k6: `winget install GrafanaLabs.k6`
2. Start the PoC with `scripts\start-poc.ps1`, or run Keycloak, the API and the Worker yourself.
3. Run:

```powershell
powershell -ExecutionPolicy Bypass -File tests\load\run-register-peak.ps1
```

The script:

- creates the students lt0001 to lt0200 (`load-users.mjs prepare`) in Keycloak and the database, with a Not recorded entry for the class in progress;
- runs k6;
- saves the summary in `results\`;
- removes the students again (`load-users.mjs cleanup`).

Passwords are read from the git-ignored `.tools\poc-secrets.json` and are never printed. The sign-in tokens are removed from the saved summary.

## Results

| Run | Machine | Build | Students | Requests | open p95 | register p95 | report p95 | Checks | Thresholds |
|---|---|---|---|---|---|---|---|---|---|
| [2026-12-16 00:20](results/register-peak_2026-12-16_0020.txt) | one Windows 11 PC; API, Worker, Keycloak, PostgreSQL and k6 on the same machine | Release build, Development settings | 200 in 60 s | 1406, 0 failed | 2.5 ms | 4.33 ms | 2.33 ms | 1200/1200 | all passed |

One machine shows the request path is light. It does not show production capacity, which is three API instances behind a load balancer (Figure 2).
