using System.ComponentModel.DataAnnotations;

namespace EmployeeManagment.Domain.Entities;

public class Admin
{
    [Key]
    public int AdminId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    // Screen-level (legacy + navigation)
    public bool CanAccessEmployees { get; set; } = true;
    public bool CanAccessAttendance { get; set; } = true;
    public bool CanAccessLoans { get; set; } = true;
    public bool CanAccessLeaves { get; set; } = true;
    public bool CanAccessRewards { get; set; } = true;
    public bool CanAccessReports { get; set; } = true;
    public bool CanAccessPayroll { get; set; } = true;
    public bool CanAccessSettings { get; set; } = false;
    public bool CanManageAdmins { get; set; } = false;

    // Action-level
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

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.Now;
}
