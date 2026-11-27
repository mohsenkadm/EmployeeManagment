using EmployeeManagment.Models;

namespace EmployeeManagment.Services;

public static class PermissionService
{
    public static bool Has(AppPermission permission)
    {
        var admin = AuthService.CurrentAdmin;
        if (admin == null || !admin.IsActive) return false;

        return permission switch
        {
            AppPermission.ViewEmployees => admin.CanAccessEmployees,
            AppPermission.AddEmployee => admin.CanAccessEmployees && admin.CanAddEmployee,
            AppPermission.EditEmployee => admin.CanAccessEmployees && admin.CanEditEmployee,
            AppPermission.DeleteEmployee => admin.CanAccessEmployees && admin.CanDeleteEmployee,
            AppPermission.ViewAttendance => admin.CanAccessAttendance,
            AppPermission.RecordAttendance => admin.CanAccessAttendance && admin.CanRecordAttendance,
            AppPermission.EditAttendance => admin.CanAccessAttendance && admin.CanEditAttendance,
            AppPermission.DeleteAttendance => admin.CanAccessAttendance && admin.CanDeleteAttendance,
            AppPermission.ViewLoans => admin.CanAccessLoans,
            AppPermission.AddLoan => admin.CanAccessLoans && admin.CanAddLoan,
            AppPermission.PayInstallment => admin.CanAccessLoans && admin.CanPayInstallment,
            AppPermission.ViewLeaves => admin.CanAccessLeaves,
            AppPermission.ManageLeaves => admin.CanAccessLeaves && admin.CanManageLeaves,
            AppPermission.ViewPayroll => admin.CanAccessPayroll,
            AppPermission.DistributePayroll => admin.CanAccessPayroll && admin.CanDistributePayroll,
            AppPermission.PaySalary => admin.CanAccessPayroll && admin.CanPaySalary,
            AppPermission.ViewPoints => admin.CanAccessRewards,
            AppPermission.AddPoints => admin.CanAccessRewards && admin.CanAddPoints,
            AppPermission.DeductPoints => admin.CanAccessRewards && admin.CanDeductPoints,
            AppPermission.ViewRewards => admin.CanAccessRewards,
            AppPermission.ApproveRewards => admin.CanAccessRewards && admin.CanApproveRewards,
            AppPermission.PayRewards => admin.CanAccessRewards && admin.CanPayRewards,
            AppPermission.ViewReports => admin.CanAccessReports,
            AppPermission.ExportReports => admin.CanAccessReports && admin.CanExportReports,
            AppPermission.ManageSettings => admin.CanAccessSettings,
            AppPermission.ManageAdmins => admin.CanManageAdmins,
            AppPermission.RecalculateRewards => admin.CanAccessRewards && admin.CanRecalculateRewards,
            _ => false
        };
    }

    public static void Require(AppPermission permission)
    {
        if (!Has(permission))
            throw new UnauthorizedAccessException($"ليس لديك صلاحية: {permission}");
    }
}
