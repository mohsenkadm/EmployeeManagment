namespace EmployeeManagment.Application.DTOs;

public class AdminDto
{
    public int AdminId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public AdminPermissionFlags Flags { get; set; } = new();
}

/// <summary>All permission flags of the Admin entity (defaults equal WPF AdminDialog/Admin defaults).</summary>
public class AdminPermissionFlags
{
    // Screen level
    public bool CanAccessEmployees { get; set; } = true;
    public bool CanAccessAttendance { get; set; } = true;
    public bool CanAccessPayroll { get; set; } = true;
    public bool CanAccessLoans { get; set; } = true;
    public bool CanAccessLeaves { get; set; } = true;
    public bool CanAccessRewards { get; set; } = true;
    public bool CanAccessReports { get; set; } = true;
    public bool CanAccessSettings { get; set; } = false;
    public bool CanManageAdmins { get; set; } = false;

    // Action level
    public bool CanAddEmployee { get; set; } = true;
    public bool CanEditEmployee { get; set; } = true;
    public bool CanDeleteEmployee { get; set; } = false;
    public bool CanRecordAttendance { get; set; } = true;
    public bool CanEditAttendance { get; set; } = true;
    public bool CanDeleteAttendance { get; set; } = false;
    public bool CanAddLoan { get; set; } = true;
    public bool CanPayInstallment { get; set; } = true;
    public bool CanDistributePayroll { get; set; } = true;
    public bool CanPaySalary { get; set; } = true;
    public bool CanAddPoints { get; set; } = true;
    public bool CanDeductPoints { get; set; } = true;
    public bool CanApproveRewards { get; set; } = true;
    public bool CanPayRewards { get; set; } = true;
    public bool CanExportReports { get; set; } = true;
    public bool CanRecalculateRewards { get; set; } = false;
    public bool CanManageLeaves { get; set; } = true;
}

public class CreateAdminRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public AdminPermissionFlags Flags { get; set; } = new();
}

/// <summary>Username cannot change (WPF disables the field). Empty password keeps the current one.</summary>
public class UpdateAdminRequest
{
    public string? Password { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public AdminPermissionFlags Flags { get; set; } = new();
}
