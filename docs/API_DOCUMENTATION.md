# Employee Management Web API — Endpoint Reference

Base URL (dev): `http://localhost:<port>/api` · Swagger UI: `/swagger` (Development only)

## Conventions

| Topic | Rule |
|---|---|
| Auth | `Authorization: Bearer <jwt>` from `POST /api/auth/login`. All endpoints except login require a token. |
| Authorization | Each endpoint has a policy `[Authorize(Policy = <Permission>)]` (JWT `permission` claims). Services re-check the permission against the Admin entity (same rules as WPF `PermissionService`), so a stale token can never exceed the stored flags. |
| Errors | JSON `{ "message": "<Arabic text>" }`. `400` validation / business rule, `403` missing permission, `404` not found, `500` unexpected. |
| Enums | Serialized as **numbers** (see [Enum values](#enum-values)). |
| Dates | ISO-8601. Time-of-day values (`TimeSpan`) use `"HH:mm:ss"`. |
| Paging | `page` (default 1), `pageSize` (default 25); invalid values fall back to 1 / 25 (WPF `PaginationHelper`). Response: `{ items, totalCount, page, pageSize, totalPages }`. |
| Transactions | Used wherever WPF used them: attendance save/bulk, loan create/pay, payroll distribute/pay salary, reward pay. |

Legend — **Perm** column = policy on the endpoint (service-level checks are noted below the table when they are more specific).

---

## Auth (`/api/auth`) — pre-existing
| Method | Route | Perm | Description |
|---|---|---|---|
| POST | `/auth/login` | anonymous | `{ username, password }` → `{ token, expiresAt, admin }` |
| GET | `/auth/me` | authenticated | Current admin + granted permissions |

## Employees (`/api/employees`) — pre-existing
| Method | Route | Perm |
|---|---|---|
| GET | `/employees?search&isActive&page&pageSize` | ViewEmployees |
| GET | `/employees/{id}` | ViewEmployees |
| POST | `/employees` | AddEmployee |
| PUT | `/employees/{id}` | EditEmployee |
| DELETE | `/employees/{id}` | DeleteEmployee |

## Dashboard (`/api/dashboard`) — pre-existing
| Method | Route | Perm |
|---|---|---|
| GET | `/dashboard/stats` | authenticated |

---

## Attendance (`/api/attendance`)
Source: `AttendanceService`, `AttendanceView`, `AttendanceDialog`, `AttendanceQuickDialog`. Late minutes / overtime / deductions are always computed by `AttendanceCalculator` (unchanged).

| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/attendance/roster?date&activeOnly=true&search&status` | ViewAttendance | Daily roster. `status`: `all`, `none`, `absent`, `waiting`, `done` (includes late), `late`. Returns `items[]` (`employeeId, name, isRegistered, attendanceId, statusText, dayFilterKey, checkInText, checkOutText`) and stats `presentCount, absentCount, lateCount, attendanceRatePercent` (computed before search/status filters). |
| GET | `/attendance?from&to&search&status&page&pageSize` | ViewAttendance | Paged history, newest first. `status`: `all`, `present` (not absent, 0 late), `absent`, `late`. |
| GET | `/attendance/{id}` | ViewAttendance | Single record |
| POST | `/attendance` | RecordAttendance | Create. Body: `{ employeeId, date, checkInTime?, checkOutTime?, isAbsent, notes? }` (times are time-of-day). Duplicate employee+day → 400. |
| PUT | `/attendance/{id}` | EditAttendance | Update (same body) |
| DELETE | `/attendance/{id}` | DeleteAttendance | Also removes the `ATTEND:{id}` auto point |
| POST | `/attendance/bulk-punch` | RecordAttendance | `{ employeeIds[], date, mode (0 CheckIn / 1 CheckOut / 2 Absent), punchTime? }` → `{ successCount, skippedCount, messages[] }` |
| POST | `/attendance/bulk-mark` | RecordAttendance | `{ employeeIds[], date, isAbsent, checkIn?, checkOut? }` → same result shape. Defaults to shift start/end from settings. |

Behaviour kept from WPF: absent ⇒ times cleared and status `Absent`; an attendance point (`حضور يومي`) is created for present records and removed for absences; bulk operations skip already-registered / absent employees and only touch active employees.

## Leaves (`/api/leaves`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/leaves?search&leaveType&status&from&to` | ViewLeaves | `status`: `all` / `approved` / `pending`. Returns `items[]` and `stats { total, approved, pending, daysThisMonth }` (stats over all leaves). |
| GET | `/leaves/{id}` | ViewLeaves | |
| POST | `/leaves` | **ManageLeaves** | `{ employeeId, leaveType, startDate, endDate, totalDays?, isApproved, reason? }`. `totalDays` defaults to `(end-start)+1`. End before start → 400. |
| PUT | `/leaves/{id}` | **ManageLeaves** | Same body |
| DELETE | `/leaves/{id}` | **ManageLeaves** | |

## Settings (`/api/settings`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/settings` | authenticated | Work times, grace minutes, default late/overtime amounts, point price (row auto-created if missing) |
| PUT | `/settings` | ManageSettings | `{ workStartTime, workEndTime, lateGraceMinutes, overtimeGraceMinutes, defaultLateDeductionAmount, defaultOvertimeHourAmount, pointPrice }`. A changed `pointPrice` writes a `PointPriceHistory` row. |
| GET | `/settings/late-rules` | authenticated | Active rules ordered by `sortOrder` |
| PUT | `/settings/late-rules` | ManageSettings | `{ rules: [{ fromMinutes, toMinutes?, deductionAmount }] }` — replaces all rules, ordered by `fromMinutes`, `sortOrder` renumbered from 1. |

## Loans (`/api/loans`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/loans?search&type` | ViewLoans | `type`: `all` / `Weekly` / `Monthly` (Monthly includes legacy `Installment`). Returns `items[]`, `totalAmount`. |
| GET | `/loans/{id}` | ViewLoans | Loan + installments + payments |
| GET | `/loans/installments?search&type&status&page&pageSize` | ViewLoans | Paged installments ordered by due date; `status` = `all` or `Due`/`PartiallyPaid`/`Paid`/`Overdue`. Unpaid past-due installments are shown as `Overdue`. Extra fields: `dueCount, overdueCount, remainingAmount`. |
| POST | `/loans` | AddLoan | `{ employeeId, amount, loanType (0 weekly / 2 monthly), installmentCount, firstDueDate?, loanDate?, notes? }`. Creates the schedule in one transaction: `installmentAmount = round(amount/count, 2)`, last installment takes the remainder; weekly = +7 days, monthly = +1 month. |
| PUT | `/loans/{id}` | AddLoan | Notes only (as WPF) |
| DELETE | `/loans/{id}` | AddLoan | Deletes payments, installments, loan |
| POST | `/loans/installments/{installmentId}/pay` | PayInstallment | `{ amount, paymentDate?, notes? }` — amount must be > 0 and ≤ remaining. Updates installment status and loan paid/fully-paid state in a transaction. |

> WPF had no explicit permission for editing/deleting a loan; the API uses `AddLoan`.

## Payroll (`/api/payroll`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/payroll/preview?periodType&from&to` | ViewPayroll | Active employees whose salary type matches the period type (0 weekly / 1 monthly). Net = base + overtime − late − loan deductions (loans deducted oldest due first, limited by available gross). |
| POST | `/payroll/distribute` | DistributePayroll | `{ periodType, periodStart, periodEnd, selectedEmployeeIds?, notes? }`. One transaction: run + items + loan installment payments (source = Payroll). Duplicate period → 400. |
| GET | `/payroll/runs` | ViewPayroll | Runs with item count and totals |
| GET | `/payroll/runs/{id}` | ViewPayroll | |
| GET | `/payroll/items?runId&take=200` | ViewPayroll | Newest first (max 1000) + `totalDistributed / totalPaid / totalRemaining` |
| POST | `/payroll/items/{payrollItemId}/pay` | PaySalary | `{ amount, paymentDate?, notes? }`; updates run status (`PartiallyPaid` / `FullyPaid`). |

## Points (`/api/points`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/points?year&search` | ViewPoints | Latest 500 ledger rows of the year + `totalSignedPoints` |
| GET | `/points/types` | ViewPoints | Active point types |
| GET | `/points/balance/{employeeId}?year` | ViewPoints | Signed balance |
| POST | `/points` | ViewPoints (gate) + **AddPoints / DeductPoints** in service by point-type effect | `{ employeeId, pointTypeId, points (>0), reason? }` |
| POST | `/points/migrate-legacy` | ManageSettings | Idempotent migration of legacy `AnnualRewards` into the ledger (WPF ran this at startup) |

## Rewards (`/api/rewards`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/rewards?year` | ViewRewards | Payouts + totals |
| POST | `/rewards/calculate` | ViewRewards (+ RecalculateRewards when `forceRecalculate`) | `{ employeeId, year, forceRecalculate }`. `total = round(max(0, Σ signed points of the year) × pointPrice, 2)`. Recalculation blocked once payments started. |
| POST | `/rewards/calculate-all` | ViewRewards | `{ year }` → `{ year, created }` for active employees without a payout |
| POST | `/rewards/{id}/approve` | ApproveRewards | |
| POST | `/rewards/{id}/pay` | PayRewards | `{ amount, paymentDate?, notes? }` — must be approved first; ≤ remaining |

## Admins (`/api/admins`) — all require **ManageAdmins**
| Method | Route | Description |
|---|---|---|
| GET | `/admins` | All admins ordered by username (no password hash) |
| GET | `/admins/{id}` | |
| POST | `/admins` | `{ username, password, fullName, isActive, flags{…} }` — username unique, password hashed with BCrypt |
| PUT | `/admins/{id}` | `{ password?, fullName, isActive, flags{…} }` — username immutable, empty password keeps the old hash |
| DELETE | `/admins/{id}` | `AdminId = 1` → 400 «لا يمكن حذف المدير الرئيسي» |

`flags` = all `CanAccess*`, `CanManageAdmins` and action-level `Can*` booleans of the Admin entity (defaults = WPF dialog defaults).

## Reports (`/api/reports`)
| Method | Route | Perm | Description |
|---|---|---|---|
| GET | `/reports` | ViewReports | The 15 report definitions (`key`, `title`, `group`) |
| GET | `/reports/{key}?search&from&to&year&status` | ViewReports | `{ key, title, columns[], rows[{column: value}], rowCount, stats[{label, value}] }` |
| GET | `/reports/{key}/export?…` | ExportReports | `.xlsx` (ClosedXML, sheet «التقرير») |

Report keys: `employees_all`, `employees_salaries`, `employees_payroll`, `att_full`, `att_absent`, `att_overtime`, `att_late`, `loans_all`, `loans_unpaid`, `loans_overdue`, `leaves_all`, `rewards_annual`, `rewards_by_type`, `rewards_ledger`, `rewards_payouts`.

Filters: `status` = `all|active|inactive` (employees: active/inactive; leaves: active = approved, inactive = pending; `employees_salaries` defaults to active); `from`/`to` for payroll, attendance and leaves; `year` for rewards reports (default current year). Row limits as WPF: payroll 500, attendance 1000, point ledger 1000.

---

## Enum values
| Enum | Values |
|---|---|
| SalaryType / PayrollPeriodType | 0 Weekly, 1 Monthly |
| AttendanceStatus | 0 Present, 1 Absent, 2 Late, 3 OnLeave |
| AttendancePunchMode | 0 CheckIn, 1 CheckOut, 2 Absent |
| LeaveType | 0 Sick, 1 Annual, 2 Emergency, 3 Unpaid |
| LoanType | 0 Weekly, 1 Installment (legacy), 2 Monthly |
| LoanStatus | 0 Active, 1 FullyPaid, 2 Cancelled |
| InstallmentStatus | 0 Due, 1 PartiallyPaid, 2 Paid, 3 Overdue |
| LoanPaymentSource | 0 Manual, 1 Payroll |
| PayrollRunStatus | 0 Draft, 1 Distributed, 2 PartiallyPaid, 3 FullyPaid |
| PointEffect | 0 Add, 1 Subtract |
| PointCategory | 0 Positive, 1 Penalty, 2 Administrative |
| PointSource | 0 AttendanceAuto, 1 Manual, 2 Penalty, 3 Administrative, 4 Legacy |
| RewardPayoutStatus | 0 Calculated, 1 Approved, 2 PartiallyPaid, 3 FullyPaid, 4 Cancelled |

## Differences from the WPF app (intentional)
- Report viewing requires **ViewReports** (WPF required ExportReports even to open a report); export requires **ExportReports**.
- Leave create/update/delete enforce **ManageLeaves** (WPF did not check).
- Loan edit/delete use **AddLoan** (no WPF check); `POST /points/migrate-legacy` uses **ManageSettings**.
- Business `InvalidOperationException`s of WPF are returned as HTTP 400 with the same Arabic messages.
- Excel numbers are written as numeric cells (WPF wrote text).
- Light input-length validation (notes/reason columns) to return 400 instead of a DB error.
