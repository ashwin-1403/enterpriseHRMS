# Module Specification: Phase 1

This document specifies the two modules in this repository: **Employee Management** and **Leave Management**. Each rule below is enforced in code and most are covered by automated tests (see §4).

---

## Data model

```mermaid
erDiagram
    DEPARTMENT ||--o{ EMPLOYEE : "has"
    EMPLOYEE ||--o{ EMPLOYEE : "manages"
    EMPLOYEE ||--o{ LEAVE_BALANCE : "holds"
    EMPLOYEE ||--o{ LEAVE_REQUEST : "applies"
    EMPLOYEE ||--o{ LEAVE_REQUEST : "reviews"
    LEAVE_TYPE ||--o{ LEAVE_BALANCE : "allocated as"
    LEAVE_TYPE ||--o{ LEAVE_REQUEST : "requested as"
    EMPLOYEE |o--o| IDENTITY_USER : "logs in as"

    DEPARTMENT {
        guid Id
        string Code UK
        string Name
        string Description
    }
    EMPLOYEE {
        guid Id
        string EmployeeCode UK
        string FirstName
        string LastName
        string Email UK
        string Phone
        date DateOfBirth
        string Gender
        date DateOfJoining
        date DateOfExit
        string Designation
        string EmploymentType
        string Status
        guid DepartmentId FK
        guid ManagerId FK
        string UserId FK
    }
    LEAVE_TYPE {
        guid Id
        string Code UK
        string Name
        decimal AnnualAllocation
        bool IsPaid
        int MaxConsecutiveDays
    }
    LEAVE_BALANCE {
        guid Id
        guid EmployeeId FK
        guid LeaveTypeId FK
        int Year
        decimal Allocated
        decimal Used
    }
    LEAVE_REQUEST {
        guid Id
        guid EmployeeId FK
        guid LeaveTypeId FK
        date StartDate
        date EndDate
        decimal TotalDays
        string Reason
        string Status
        guid ReviewedById FK
        datetime ReviewedAtUtc
        string ReviewerComment
    }
    HOLIDAY {
        guid Id
        date Date UK
        string Name
    }
```

Every business table also has the audit columns `CreatedAtUtc`, `CreatedBy`, `ModifiedAtUtc`, `ModifiedBy` and `IsDeleted`. The persistence layer fills them in automatically. Business tables are in the `hr` schema and login tables are in the `identity` schema.

---

## 1. Module 1: Employee Management

### 1.1 Purpose
The single source of truth for who works in the organisation, where they sit and who they report to. Every other module (leave, attendance, payroll and so on) depends on this employee master.

### 1.2 Features

| ID | Feature | Who |
|---|---|---|
| EM-01 | **Employee directory**: search by name, email, code or designation; filter by department and status; sort; paginate | All signed-in users |
| EM-02 | **Employee profile**: personal and job details, reporting manager, direct reports | All signed-in users |
| EM-03 | **Leave balance on profile**: shown only to HR, Admin or the employee's manager | HR, Admin, Manager |
| EM-04 | **Onboard employee**: create a record; employee code generated; leave balances allocated | HR, Admin |
| EM-05 | **Edit employee**: personal and job details, department, manager, status (Active / On Probation / On Notice) | HR, Admin |
| EM-06 | **Deactivate (off-board)**: set last working day; record kept for audit | HR, Admin |
| EM-07 | **Dashboard**: active headcount, on leave today, pending approvals, new joiners, headcount by department | All signed-in users |

### 1.3 Business rules

| ID | Rule |
|---|---|
| EM-R1 | The employee code is generated as `EMP` + a 4-digit sequence (`EMP0001`, `EMP0002`, …). Codes are never reused, including codes of deleted records. |
| EM-R2 | Work email is required, must be valid, and must be unique across employees. It is stored in lowercase. |
| EM-R3 | Department is required and must exist. |
| EM-R4 | If a date of birth is given, the employee must be at least 18 years old. |
| EM-R5 | Date of joining cannot be more than 3 months in the future. |
| EM-R6 | The reporting manager must be an existing, non-inactive employee. An employee cannot report to themselves. |
| EM-R7 | **No circular reporting lines.** Assigning a manager whose own chain leads back to the employee is rejected. |
| EM-R8 | On onboarding, a leave balance is created for every leave type for the current year, **pro-rated** from the joining month (see LM-R9). |
| EM-R9 | Deactivation requires an exit date on or after the joining date. The employee becomes *Inactive* and all of their *Pending* leave requests are withdrawn automatically. |
| EM-R10 | Inactive employees cannot be edited and cannot be chosen as a manager. |
| EM-R11 | Records are never physically deleted (soft delete). |

### 1.4 Screens

| Screen | Route | Notes |
|---|---|---|
| Employee directory | `/Employees` | Filter bar, paged table, status badges |
| Employee profile | `/Employees/Details/{id}` | Profile, direct reports, leave balance, *Edit* and *Deactivate* actions |
| Onboard employee | `/Employees/Create` | Personal details + job details + date of joining |
| Edit employee | `/Employees/Edit/{id}` | Same form plus employment status |
| Deactivate | Modal on the profile page | Last working day |

### 1.5 API

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/employees` | Directory search (`search`, `departmentId`, `status`, `sortBy`, `page`, `pageSize`) |
| GET | `/api/v1/employees/{id}` | Employee details including direct reports |
| POST | `/api/v1/employees` | Onboard; returns `201` with the new id |
| PUT | `/api/v1/employees/{id}` | Update |
| POST | `/api/v1/employees/{id}/deactivate` | Off-board (`{ "exitDate": "2026-12-31" }`) |

---

## 2. Module 2: Leave Management

### 2.1 Purpose
Self-service leave for employees and a controlled approval workflow for managers and HR. Balances are always correct and visible to the people who need them.

### 2.2 Configuration (seeded and editable in the database)

| Leave type | Code | Annual days | Paid | Max per request |
|---|---|---|---|---|
| Casual Leave | CL | 12 | Yes | 3 working days |
| Sick Leave | SL | 10 | Yes | — |
| Earned Leave | EL | 18 | Yes | — |
| Leave Without Pay | LWP | 30 | No | — |

The company holiday calendar (New Year, Republic Day, Independence Day, Gandhi Jayanti, Christmas) is seeded for the current year.

### 2.3 Features

| ID | Feature | Who |
|---|---|---|
| LM-01 | **My leave**: a balance card per leave type (allocated / used / pending / available) and request history with status and reviewer comments | Every employee |
| LM-02 | **Apply for leave**: leave type, date range, reason; live available balance shown alongside | Every employee |
| LM-03 | **Cancel request**: withdraw a pending request, or an approved one that has not started yet | Request owner |
| LM-04 | **Approval inbox**: pending requests from the reviewer's scope, approve with an optional comment or reject with a mandatory comment | Line manager, HR, Admin |
| LM-05 | **Balance enquiry**: view another employee's balance | HR, Admin, that employee's manager |

### 2.4 Workflow

```mermaid
stateDiagram-v2
    [*] --> Pending : Employee applies
    Pending --> Approved : Manager / HR approves<br/>(balance deducted)
    Pending --> Rejected : Manager / HR rejects<br/>(comment required)
    Pending --> Cancelled : Employee cancels<br/>or employee deactivated
    Approved --> Cancelled : Employee cancels before start date<br/>(balance restored)
    Approved --> [*]
    Rejected --> [*]
    Cancelled --> [*]
```

### 2.5 Business rules

| ID | Rule |
|---|---|
| LM-R1 | Start date cannot be in the past; end date cannot be before start date; a request cannot span two calendar years. Reason is required (max 500 characters). |
| LM-R2 | **Chargeable days = working days only.** Saturdays, Sundays and company holidays are excluded. A request that covers only non-working days is rejected. |
| LM-R3 | A request cannot exceed the leave type's *max consecutive days* (e.g. Casual Leave ≤ 3). |
| LM-R4 | A request cannot overlap another *Pending* or *Approved* request of the same employee. |
| LM-R5 | **Available balance = Allocated − Used − Pending.** Days in pending requests are reserved, so an employee cannot over-apply across several requests. |
| LM-R6 | **Approval authority:** HR Manager and Admin can review any request. Otherwise only the applicant's **direct reporting manager** can. Nobody can review their own request. |
| LM-R7 | Approval deducts the days from the balance **in the same transaction** as the status change. |
| LM-R8 | Only *Pending* requests can be approved or rejected. Rejection needs a comment. |
| LM-R9 | **Pro-rata entitlement** for joiners: `annual × (months remaining including the joining month) ÷ 12`, rounded down to the nearest 0.5 day. |
| LM-R10 | Cancelling an *Approved* request is allowed only before its start date, and it restores the days to the balance. |
| LM-R11 | Inactive employees cannot apply for leave. |

### 2.6 Screens

| Screen | Route |
|---|---|
| My leave | `/Leave` |
| Apply for leave | `/Leave/Apply` |
| Approvals | `/Leave/Approvals` |

### 2.7 API

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/leave/types` | Leave type catalogue |
| GET | `/api/v1/leave/balances?employeeId=&year=` | Balances (own by default) |
| GET | `/api/v1/leave/requests/mine?status=` | Own request history |
| POST | `/api/v1/leave/requests` | Apply (`leaveTypeId`, `startDate`, `endDate`, `reason`) |
| POST | `/api/v1/leave/requests/{id}/cancel` | Cancel own request |
| GET | `/api/v1/leave/approvals` | Approval inbox |
| POST | `/api/v1/leave/requests/{id}/approve` | Approve (`{ "comment": "..." }`) |
| POST | `/api/v1/leave/requests/{id}/reject` | Reject (`{ "comment": "required" }`) |

---

## 3. Security matrix

| Capability | Employee | Line Manager | HR Manager | Admin |
|---|:-:|:-:|:-:|:-:|
| View dashboard and directory | ✅ | ✅ | ✅ | ✅ |
| Onboard / edit / deactivate employees | — | — | ✅ | ✅ |
| Apply for / cancel own leave | ✅ | ✅ | ✅ | ✅ |
| Approve or reject leave | — | Direct reports only | All | All |
| View another employee's leave balance | — | Direct reports only | All | All |

Other controls: password policy (8+ characters, upper/lower/digit/symbol), lockout after 5 failed attempts for 15 minutes, HttpOnly auth cookie with 8-hour sliding expiry, antiforgery tokens on every form, and a fallback policy that makes every page require sign-in unless it is explicitly marked anonymous.

---

## 4. Test coverage

| Area | Examples of what is tested |
|---|---|
| Working days & pro-rata | Weekends and holidays excluded; weekend-only range = 0; pro-rata by joining month; half-day rounding |
| Leave state machine | Approve / reject / cancel transitions; no double approval; no self-review; reject needs a comment; no cancelling approved leave that has started |
| Leave balance | Consume / restore; cannot over-consume |
| Apply leave (full pipeline) | Past-date validation; max-consecutive limit; overlap detection; pending days reserved against the balance |
| Approvals | Manager approves direct report and the balance is deducted; non-manager is forbidden; HR can approve anyone; inbox scoped per reviewer |
| Employee lifecycle | Code generation + pro-rated balances; duplicate email; under-age DOB; circular reporting line; deactivation withdraws pending leave |
| Platform | Audit stamping; soft delete; directory search and paging; not-found handling |

Run with `dotnet test`. The result is **46 tests, all passing**.

---

## 5. Out of scope for Phase 1 (planned for Phase 1.1)

- Email / in-app notifications on apply, approve and reject
- Half-day and hourly leave
- Year-end carry-forward and encashment rules
- Team leave calendar view
- Admin screens for leave types and holidays (currently managed through seed data and the database)
- Bulk employee import/export (Excel)
- Creating a login account from the onboarding screen
- Multi-level approval chains
