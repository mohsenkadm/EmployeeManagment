// DTO shapes mirroring backend EmployeeManagment.Application.DTOs (camelCase JSON, enums as numbers)

export interface Paged<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

/* ---------- Enums ---------- */
export const SalaryType = { Weekly: 0, Monthly: 1 } as const
export const AttendanceStatus = { Present: 0, Absent: 1, Late: 2, OnLeave: 3 } as const
export const PunchMode = { CheckIn: 0, CheckOut: 1, Absent: 2 } as const
export const LeaveType = { Sick: 0, Annual: 1, Emergency: 2, Unpaid: 3 } as const
export const LoanType = { Weekly: 0, Installment: 1, Monthly: 2 } as const
export const InstallmentStatus = { Due: 0, PartiallyPaid: 1, Paid: 2, Overdue: 3 } as const
export const PayrollRunStatus = { Draft: 0, Distributed: 1, PartiallyPaid: 2, FullyPaid: 3 } as const
export const RewardStatus = { Calculated: 0, Approved: 1, PartiallyPaid: 2, FullyPaid: 3, Cancelled: 4 } as const
export const PointEffect = { Add: 0, Subtract: 1 } as const

export const salaryTypeLabels: Record<number, string> = { 0: 'أسبوعي', 1: 'شهري' }
export const leaveTypeLabels: Record<number, string> = { 0: 'مرضية', 1: 'سنوية', 2: 'طارئة', 3: 'بدون راتب' }
export const loanTypeLabels: Record<number, string> = { 0: 'أسبوعي', 1: 'شهري', 2: 'شهري' }
export const installmentStatusLabels: Record<number, string> = {
  0: 'مستحق',
  1: 'مدفوع جزئياً',
  2: 'مدفوع',
  3: 'متأخر',
}
export const payrollStatusLabels: Record<number, string> = {
  0: 'مسودة',
  1: 'تم التوزيع',
  2: 'مدفوع جزئياً',
  3: 'مدفوع بالكامل',
}
export const rewardStatusLabels: Record<number, string> = {
  0: 'محسوبة',
  1: 'معتمدة',
  2: 'مدفوعة جزئياً',
  3: 'مدفوعة بالكامل',
  4: 'ملغاة',
}
export const pointSourceLabels: Record<number, string> = {
  0: 'حضور تلقائي',
  1: 'يدوي',
  2: 'جزاء',
  3: 'إداري',
  4: 'قديم',
}
export const loanStatusLabels: Record<number, string> = { 0: 'نشط', 1: 'مسدد', 2: 'ملغي' }

/* ---------- Auth ---------- */
export interface AdminInfo {
  adminId: number
  username: string
  fullName: string
  permissions: string[]
}
export interface LoginResponse {
  token: string | null
  expiresAt: string | null
  admin: AdminInfo
}

/* ---------- Dashboard ---------- */
export interface DashboardStats {
  totalEmployees: number
  presentToday: number
  absentToday: number
  lateToday: number
  payrollTotal: number
  payrollPaid: number
  overdueInstallments: number
  rewardsDue: number
}

/* ---------- Employees ---------- */
export interface Employee {
  employeeId: number
  name: string
  phoneNumber: string
  salary: number
  salaryType: number
  lateDeductionAmount: number
  overtimeHourAmount: number
  workAddress: string
  isActive: boolean
  createdDate: string
}
export interface SaveEmployeeRequest {
  name: string
  phoneNumber: string
  salary: number
  salaryType: number
  lateDeductionAmount: number
  overtimeHourAmount: number
  workAddress: string
  isActive: boolean
}

/* ---------- Attendance ---------- */
export interface RosterItem {
  employeeId: number
  name: string
  isActive: boolean
  isRegistered: boolean
  attendanceId: number | null
  statusText: string
  dayFilterKey: 'none' | 'absent' | 'waiting' | 'late' | 'done'
  checkInText: string
  checkOutText: string
}
export interface DailyRoster {
  date: string
  items: RosterItem[]
  presentCount: number
  absentCount: number
  lateCount: number
  attendanceRatePercent: number
}
export interface AttendanceRecord {
  attendanceId: number
  employeeId: number
  employeeName: string
  date: string
  checkInTime: string | null
  checkOutTime: string | null
  extraHours: number
  lateMinutes: number
  workedHours: number
  lateDeductionValue: number
  overtimeBonusValue: number
  status: number
  isAbsent: boolean
  notes: string | null
}
export interface SaveAttendanceRequest {
  employeeId: number
  date: string
  checkInTime?: string | null
  checkOutTime?: string | null
  isAbsent: boolean
  notes?: string | null
}
export interface BulkPunchRequest {
  employeeIds: number[]
  date: string
  mode: number
  punchTime?: string | null
}
export interface BulkResult {
  successCount: number
  skippedCount: number
  messages: string[]
}

/* ---------- Leaves ---------- */
export interface Leave {
  leaveId: number
  employeeId: number
  employeeName: string
  leaveType: number
  leaveTypeText: string
  startDate: string
  endDate: string
  totalDays: number
  isApproved: boolean
  statusText: string
  reason: string
}
export interface LeaveList {
  items: Leave[]
  stats: { total: number; approved: number; pending: number; daysThisMonth: number }
}
export interface SaveLeaveRequest {
  employeeId: number
  leaveType: number
  startDate: string
  endDate: string
  totalDays?: number | null
  isApproved: boolean
  reason?: string | null
}

/* ---------- Settings ---------- */
export interface SystemSettings {
  workStartTime: string
  workEndTime: string
  lateGraceMinutes: number
  overtimeGraceMinutes: number
  defaultLateDeductionAmount: number
  defaultOvertimeHourAmount: number
  pointPrice: number
  updatedAt: string
}
export type SaveSettingsRequest = Omit<SystemSettings, 'updatedAt'>
export interface LateRule {
  fromMinutes: number
  toMinutes: number | null
  deductionAmount: number
  sortOrder?: number
}

/* ---------- Loans ---------- */
export interface Loan {
  loanId: number
  employeeId: number
  employeeName: string
  amount: number
  loanType: number
  loanTypeText: string
  installmentCount: number
  installmentAmount: number
  firstDueDate: string
  paidAmount: number
  remaining: number
  loanDate: string
  status: number
  isFullyPaid: boolean
  notes: string | null
}
export interface LoanList {
  items: Loan[]
  totalAmount: number
}
export interface Installment {
  installmentId: number
  loanId: number
  employeeId: number
  employeeName: string
  sequenceNumber: number
  dueDate: string
  amountDue: number
  amountPaid: number
  remaining: number
  status: number
}
export interface InstallmentPage extends Paged<Installment> {
  dueCount: number
  overdueCount: number
  remainingAmount: number
}
export interface CreateLoanRequest {
  employeeId: number
  amount: number
  loanType: number
  installmentCount: number
  firstDueDate?: string | null
  loanDate?: string | null
  notes?: string | null
}
export interface PayRequest {
  amount: number
  paymentDate?: string | null
  notes?: string | null
}

/* ---------- Payroll ---------- */
export interface PayrollPreviewItem {
  isSelected: boolean
  employeeId: number
  employeeName: string
  baseSalary: number
  presentDays: number
  absentDays: number
  lateDeductions: number
  overtimeBonuses: number
  loanDeductions: number
  netSalary: number
  installmentIds: number[]
}
export interface PayrollPreview {
  periodType: number
  periodStart: string
  periodEnd: string
  items: PayrollPreviewItem[]
  totalNetSalary: number
}
export interface PayrollRun {
  payrollRunId: number
  periodType: number
  periodStart: string
  periodEnd: string
  createdAt: string
  status: number
  notes: string | null
  itemsCount: number
  totalNetSalary: number
  totalPaid: number
  totalRemaining: number
}
export interface PayrollItem {
  payrollItemId: number
  payrollRunId: number
  periodType: number
  periodStart: string
  periodEnd: string
  employeeId: number
  employeeName: string
  baseSalary: number
  presentDays: number
  absentDays: number
  lateDeductions: number
  overtimeBonuses: number
  loanDeductions: number
  otherDeductions: number
  otherAdditions: number
  netSalary: number
  paidAmount: number
  remaining: number
}
export interface PayrollItemsResult {
  items: PayrollItem[]
  totalDistributed: number
  totalPaid: number
  totalRemaining: number
}

/* ---------- Points & Rewards ---------- */
export interface PointType {
  pointTypeId: number
  name: string
  description: string | null
  defaultValue: number
  effect: number
  category: number
  isActive: boolean
}
export interface PointLedgerRow {
  pointLedgerId: number
  employeeId: number
  employeeName: string
  pointTypeId: number | null
  pointTypeName: string | null
  points: number
  signedPoints: number
  effect: number
  source: number
  reason: string | null
  createdAt: string
  year: number
}
export interface PointLedgerResult {
  year: number
  items: PointLedgerRow[]
  totalSignedPoints: number
}
export interface RewardPayout {
  annualRewardPayoutId: number
  employeeId: number
  employeeName: string
  year: number
  pointsUsed: number
  pointPriceSnapshot: number
  totalAmount: number
  paidAmount: number
  remaining: number
  status: number
  calculatedAt: string
  approvedAt: string | null
}
export interface RewardPayoutList {
  year: number
  items: RewardPayout[]
  totalAmount: number
  totalPaid: number
  totalRemaining: number
}

/* ---------- Reports ---------- */
export interface ReportDefinition {
  key: string
  title: string
  group: string
}
export interface ReportResult {
  key: string
  title: string
  columns: string[]
  rows: Record<string, unknown>[]
  rowCount: number
  stats: { label: string; value: number }[]
}

/* ---------- Admins ---------- */
export interface AdminFlags {
  canAccessEmployees: boolean
  canAccessAttendance: boolean
  canAccessPayroll: boolean
  canAccessLoans: boolean
  canAccessLeaves: boolean
  canAccessRewards: boolean
  canAccessReports: boolean
  canAccessSettings: boolean
  canManageAdmins: boolean
  canAddEmployee: boolean
  canEditEmployee: boolean
  canDeleteEmployee: boolean
  canRecordAttendance: boolean
  canEditAttendance: boolean
  canDeleteAttendance: boolean
  canAddLoan: boolean
  canPayInstallment: boolean
  canDistributePayroll: boolean
  canPaySalary: boolean
  canAddPoints: boolean
  canDeductPoints: boolean
  canApproveRewards: boolean
  canPayRewards: boolean
  canExportReports: boolean
  canRecalculateRewards: boolean
  canManageLeaves: boolean
}
export interface AdminUser {
  adminId: number
  username: string
  fullName: string
  isActive: boolean
  createdDate: string
  flags: AdminFlags
}
export interface SaveAdminRequest {
  username?: string
  password?: string
  fullName: string
  isActive: boolean
  flags: AdminFlags
}

/* ---------- Permissions ---------- */
export const P = {
  ViewEmployees: 'ViewEmployees',
  AddEmployee: 'AddEmployee',
  EditEmployee: 'EditEmployee',
  DeleteEmployee: 'DeleteEmployee',
  ViewAttendance: 'ViewAttendance',
  RecordAttendance: 'RecordAttendance',
  EditAttendance: 'EditAttendance',
  DeleteAttendance: 'DeleteAttendance',
  ViewLoans: 'ViewLoans',
  AddLoan: 'AddLoan',
  PayInstallment: 'PayInstallment',
  ViewLeaves: 'ViewLeaves',
  ManageLeaves: 'ManageLeaves',
  ViewPayroll: 'ViewPayroll',
  DistributePayroll: 'DistributePayroll',
  PaySalary: 'PaySalary',
  ViewPoints: 'ViewPoints',
  AddPoints: 'AddPoints',
  DeductPoints: 'DeductPoints',
  ViewRewards: 'ViewRewards',
  ApproveRewards: 'ApproveRewards',
  PayRewards: 'PayRewards',
  ViewReports: 'ViewReports',
  ExportReports: 'ExportReports',
  ManageSettings: 'ManageSettings',
  ManageAdmins: 'ManageAdmins',
  RecalculateRewards: 'RecalculateRewards',
} as const
export type Permission = (typeof P)[keyof typeof P]
