using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.Common.Permissions;

/// <summary>
/// String names mirroring the WPF AppPermission enum (usable as claim values / policy names).
/// </summary>
public static class AppPermissions
{
    public const string ClaimType = "permission";

    public const string ViewEmployees = nameof(ViewEmployees);
    public const string AddEmployee = nameof(AddEmployee);
    public const string EditEmployee = nameof(EditEmployee);
    public const string DeleteEmployee = nameof(DeleteEmployee);
    public const string ViewAttendance = nameof(ViewAttendance);
    public const string RecordAttendance = nameof(RecordAttendance);
    public const string EditAttendance = nameof(EditAttendance);
    public const string DeleteAttendance = nameof(DeleteAttendance);
    public const string ViewLoans = nameof(ViewLoans);
    public const string AddLoan = nameof(AddLoan);
    public const string PayInstallment = nameof(PayInstallment);
    public const string ViewLeaves = nameof(ViewLeaves);
    public const string ManageLeaves = nameof(ManageLeaves);
    public const string ViewPayroll = nameof(ViewPayroll);
    public const string DistributePayroll = nameof(DistributePayroll);
    public const string PaySalary = nameof(PaySalary);
    public const string ViewPoints = nameof(ViewPoints);
    public const string AddPoints = nameof(AddPoints);
    public const string DeductPoints = nameof(DeductPoints);
    public const string ViewRewards = nameof(ViewRewards);
    public const string ApproveRewards = nameof(ApproveRewards);
    public const string PayRewards = nameof(PayRewards);
    public const string ViewReports = nameof(ViewReports);
    public const string ExportReports = nameof(ExportReports);
    public const string ManageSettings = nameof(ManageSettings);
    public const string ManageAdmins = nameof(ManageAdmins);
    public const string RecalculateRewards = nameof(RecalculateRewards);

    public static IReadOnlyList<string> All { get; } =
        Enum.GetValues<AppPermission>().Select(p => p.ToString()).ToArray();
}

/// <summary>Maps Admin entity flags to permissions. Logic copied from WPF PermissionService.Has.</summary>
public static class AdminPermissionMapper
{
    public static bool Has(Admin? admin, AppPermission permission)
    {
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

    public static void Require(Admin? admin, AppPermission permission)
    {
        if (!Has(admin, permission))
            throw new UnauthorizedAccessException($"ليس لديك صلاحية: {permission}");
    }

    /// <summary>All permissions granted to the admin (names match <see cref="AppPermissions"/>).</summary>
    public static List<string> GetGranted(Admin? admin) =>
        Enum.GetValues<AppPermission>().Where(p => Has(admin, p)).Select(p => p.ToString()).ToList();
}
