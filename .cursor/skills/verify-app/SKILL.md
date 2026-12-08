---
name: verify-app
description: Build, test, run and smoke-test the HRMS web app (UI + API) to prove a change works. Use before saying a task is done, after touching controllers, views, auth, Program.cs or anything users see.
---

# Verify the app

## 1. Build and test
```bash
dotnet build EnterpriseHRMS.sln -c Release     # must be 0 warnings
dotnet test  EnterpriseHRMS.sln -c Release --no-build
```

## 2. Run in demo mode (no database needed)
```bash
# PowerShell
$env:Database__Provider="InMemory"; dotnet run --project src/Hrms.Web --urls http://localhost:5180
# bash
Database__Provider=InMemory dotnet run --project src/Hrms.Web --urls http://localhost:5180
```
Data is re-seeded on every start. Wait for `GET /health` → `Healthy`.

## 3. Walk the role matrix
| Login | Password | Must be able to | Must NOT be able to |
|---|---|---|---|
| employee@hrms.local | Employee@123 | Dashboard, directory, apply/cancel own leave | `/Employees/Create`, `/Leave/Approvals` (→ Access denied) |
| manager@hrms.local | Manager@123 | Approve/reject Ananya's (direct report) leave | Approve leave of people outside the team (403) |
| hr@hrms.local | Hr@12345 | Onboard / edit / deactivate, approve anyone | — |
| admin@hrms.local | Admin@123 | Everything | — |

Core scenario: employee applies → manager approves → employee's balance shows the days as *Used* → employee cancels a future approved leave → days return.

## 4. API checks (curl with a cookie jar, after logging in through `/Account/Login`)
Expected status codes — anything else is a bug:
| Call | Expect |
|---|---|
| any `/api/...` without a cookie | 401 (not a 302 redirect) |
| employee `POST /api/v1/employees` | 403 |
| invalid body | 400 `application/problem+json` with `errors` |
| approve an already-approved request | 422 with `detail` |
| unknown id | 404 |
| `/swagger/v1/swagger.json` (Development) | 200 |

Login form posts need the `__RequestVerificationToken` from the GET page.

## 5. Look at the logs
Console (Serilog). Any `ERR` line during the walkthrough needs explaining. 500s on `/Home/Error` with an antiforgery message mean an API error was re-executed into MVC — see `.cursor/docs/gotchas.md`.

## 6. Stop the app
Stop the `Hrms.Web` process so the next build isn't blocked by a locked DLL.
