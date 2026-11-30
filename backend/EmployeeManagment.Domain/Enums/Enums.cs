namespace EmployeeManagment.Domain.Enums;

public enum SalaryType
{
    Weekly = 0,
    Monthly = 1
}

public enum AttendanceStatus
{
    Present = 0,
    Absent = 1,
    Late = 2,
    OnLeave = 3
}

public enum LoanStatus
{
    Active = 0,
    FullyPaid = 1,
    Cancelled = 2
}

public enum InstallmentStatus
{
    Due = 0,
    PartiallyPaid = 1,
    Paid = 2,
    Overdue = 3
}

public enum LoanPaymentSource
{
    Manual = 0,
    Payroll = 1
}

public enum PayrollPeriodType
{
    Weekly = 0,
    Monthly = 1
}

public enum PayrollRunStatus
{
    Draft = 0,
    Distributed = 1,
    PartiallyPaid = 2,
    FullyPaid = 3
}

public enum PointEffect
{
    Add = 0,
    Subtract = 1
}

public enum PointCategory
{
    Positive = 0,
    Penalty = 1,
    Administrative = 2
}

public enum PointSource
{
    AttendanceAuto = 0,
    Manual = 1,
    Penalty = 2,
    Administrative = 3,
    Legacy = 4
}

public enum RewardPayoutStatus
{
    Calculated = 0,
    Approved = 1,
    PartiallyPaid = 2,
    FullyPaid = 3,
    Cancelled = 4
}

public enum AppPermission
{
    ViewEmployees,
    AddEmployee,
    EditEmployee,
    DeleteEmployee,
    ViewAttendance,
    RecordAttendance,
    EditAttendance,
    DeleteAttendance,
    ViewLoans,
    AddLoan,
    PayInstallment,
    ViewLeaves,
    ManageLeaves,
    ViewPayroll,
    DistributePayroll,
    PaySalary,
    ViewPoints,
    AddPoints,
    DeductPoints,
    ViewRewards,
    ApproveRewards,
    PayRewards,
    ViewReports,
    ExportReports,
    ManageSettings,
    ManageAdmins,
    RecalculateRewards
}
