# HR glossary (as used in this codebase)

| Term | Meaning here | In code |
|---|---|---|
| **Employee master** | The single record of a person employed by the company; every module links to it | `Employee` |
| **Employee code** | Human-readable ID `EMP0001…`, never reused | `Employee.EmployeeCode`, generated in `CreateEmployeeCommandHandler` |
| **Reporting manager / line manager** | The person an employee reports to; approves their leave | `Employee.ManagerId` |
| **Direct reports** | Employees whose `ManagerId` is this person | `EmployeeDetailsDto.DirectReports` |
| **Onboarding** | Creating the employee record on joining (+ leave allocation) | `CreateEmployeeCommand` |
| **Off-boarding / deactivation** | Ending employment: status Inactive + exit date; record kept | `DeactivateEmployeeCommand` |
| **Probation** | Initial period after joining before confirmation | `EmploymentStatus.OnProbation` |
| **Notice period** | Employee has resigned / been given notice, still working | `EmploymentStatus.OnNotice` |
| **Date of exit / last working day (LWD)** | Final day of employment | `Employee.DateOfExit` |
| **F&F (full and final settlement)** | Final pay-out on exit — Payroll module, not built | — |
| **Leave type** | Category of leave with its own entitlement | `LeaveType` |
| **CL / SL / EL** | Casual / Sick / Earned (privilege) Leave | seed codes |
| **LWP** | Leave Without Pay — unpaid, deducted from salary in Payroll | `LeaveType.IsPaid = false` |
| **Entitlement / allocation** | Days granted for a year | `LeaveBalance.Allocated` |
| **Pro-rata** | Entitlement reduced for a mid-year joiner, by months remaining | `LeavePolicy.ProRate` |
| **Used** | Days of *approved* leave | `LeaveBalance.Used` |
| **Pending** | Days in requests awaiting approval — reserved, not yet used | computed in `GetLeaveBalancesQuery` |
| **Available** | Allocated − Used − Pending (what the employee can still apply for) | `LeaveBalanceDto.Available` |
| **Working days / chargeable days** | Days counted against the balance: excludes weekends and holidays | `WorkingDayCalculator` |
| **Sandwich rule** | Some companies count weekends between two leave days as leave. **Not** applied here (open question) | — |
| **Carry-forward** | Unused days moved to next year (with a cap) — not built | — |
| **Encashment** | Unused days paid out — not built | — |
| **Comp-off** | Leave earned for working a holiday/weekend — not built | — |
| **HRBP / HR Manager** | HR person with organisation-wide authority | role `HRManager` |
