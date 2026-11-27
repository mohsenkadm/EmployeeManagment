using System.Windows;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class AdminDialog : Window
{
    private readonly Admin? _admin;
    private readonly bool _isEdit;

    public AdminDialog(Admin? admin = null)
    {
        InitializeComponent();
        _admin = admin;
        _isEdit = admin != null;
        if (_isEdit && _admin != null)
        {
            HeaderText.Text = "تعديل بيانات المدير";
            PasswordHint.Visibility = Visibility.Visible;
            LoadAdminData();
        }
    }

    private void LoadAdminData()
    {
        if (_admin == null) return;
        UsernameTextBox.Text = _admin.Username;
        UsernameTextBox.IsEnabled = false;
        FullNameTextBox.Text = _admin.FullName;
        CanAccessEmployeesCheckBox.IsChecked = _admin.CanAccessEmployees;
        CanAccessAttendanceCheckBox.IsChecked = _admin.CanAccessAttendance;
        CanAccessPayrollCheckBox.IsChecked = _admin.CanAccessPayroll;
        CanAccessLoansCheckBox.IsChecked = _admin.CanAccessLoans;
        CanAccessLeavesCheckBox.IsChecked = _admin.CanAccessLeaves;
        CanAccessRewardsCheckBox.IsChecked = _admin.CanAccessRewards;
        CanAccessReportsCheckBox.IsChecked = _admin.CanAccessReports;
        CanAccessSettingsCheckBox.IsChecked = _admin.CanAccessSettings;
        CanManageAdminsCheckBox.IsChecked = _admin.CanManageAdmins;
        CanAddEmployeeCheckBox.IsChecked = _admin.CanAddEmployee;
        CanEditEmployeeCheckBox.IsChecked = _admin.CanEditEmployee;
        CanDeleteEmployeeCheckBox.IsChecked = _admin.CanDeleteEmployee;
        CanRecordAttendanceCheckBox.IsChecked = _admin.CanRecordAttendance;
        CanEditAttendanceCheckBox.IsChecked = _admin.CanEditAttendance;
        CanDeleteAttendanceCheckBox.IsChecked = _admin.CanDeleteAttendance;
        CanAddLoanCheckBox.IsChecked = _admin.CanAddLoan;
        CanPayInstallmentCheckBox.IsChecked = _admin.CanPayInstallment;
        CanDistributePayrollCheckBox.IsChecked = _admin.CanDistributePayroll;
        CanPaySalaryCheckBox.IsChecked = _admin.CanPaySalary;
        CanAddPointsCheckBox.IsChecked = _admin.CanAddPoints;
        CanDeductPointsCheckBox.IsChecked = _admin.CanDeductPoints;
        CanApproveRewardsCheckBox.IsChecked = _admin.CanApproveRewards;
        CanPayRewardsCheckBox.IsChecked = _admin.CanPayRewards;
        CanExportReportsCheckBox.IsChecked = _admin.CanExportReports;
        CanRecalculateRewardsCheckBox.IsChecked = _admin.CanRecalculateRewards;
        CanManageLeavesCheckBox.IsChecked = _admin.CanManageLeaves;
        IsActiveCheckBox.IsChecked = _admin.IsActive;
    }

    private void ApplyFlags(Admin admin)
    {
        admin.FullName = FullNameTextBox.Text.Trim();
        admin.CanAccessEmployees = CanAccessEmployeesCheckBox.IsChecked ?? false;
        admin.CanAccessAttendance = CanAccessAttendanceCheckBox.IsChecked ?? false;
        admin.CanAccessPayroll = CanAccessPayrollCheckBox.IsChecked ?? false;
        admin.CanAccessLoans = CanAccessLoansCheckBox.IsChecked ?? false;
        admin.CanAccessLeaves = CanAccessLeavesCheckBox.IsChecked ?? false;
        admin.CanAccessRewards = CanAccessRewardsCheckBox.IsChecked ?? false;
        admin.CanAccessReports = CanAccessReportsCheckBox.IsChecked ?? false;
        admin.CanAccessSettings = CanAccessSettingsCheckBox.IsChecked ?? false;
        admin.CanManageAdmins = CanManageAdminsCheckBox.IsChecked ?? false;
        admin.CanAddEmployee = CanAddEmployeeCheckBox.IsChecked ?? false;
        admin.CanEditEmployee = CanEditEmployeeCheckBox.IsChecked ?? false;
        admin.CanDeleteEmployee = CanDeleteEmployeeCheckBox.IsChecked ?? false;
        admin.CanRecordAttendance = CanRecordAttendanceCheckBox.IsChecked ?? false;
        admin.CanEditAttendance = CanEditAttendanceCheckBox.IsChecked ?? false;
        admin.CanDeleteAttendance = CanDeleteAttendanceCheckBox.IsChecked ?? false;
        admin.CanAddLoan = CanAddLoanCheckBox.IsChecked ?? false;
        admin.CanPayInstallment = CanPayInstallmentCheckBox.IsChecked ?? false;
        admin.CanDistributePayroll = CanDistributePayrollCheckBox.IsChecked ?? false;
        admin.CanPaySalary = CanPaySalaryCheckBox.IsChecked ?? false;
        admin.CanAddPoints = CanAddPointsCheckBox.IsChecked ?? false;
        admin.CanDeductPoints = CanDeductPointsCheckBox.IsChecked ?? false;
        admin.CanApproveRewards = CanApproveRewardsCheckBox.IsChecked ?? false;
        admin.CanPayRewards = CanPayRewardsCheckBox.IsChecked ?? false;
        admin.CanExportReports = CanExportReportsCheckBox.IsChecked ?? false;
        admin.CanRecalculateRewards = CanRecalculateRewardsCheckBox.IsChecked ?? false;
        admin.CanManageLeaves = CanManageLeavesCheckBox.IsChecked ?? false;
        admin.IsActive = IsActiveCheckBox.IsChecked ?? false;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
        {
            UiHelper.Warning("أدخل اسم المستخدم");
            return;
        }
        if (!_isEdit && string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            UiHelper.Warning("أدخل كلمة المرور");
            return;
        }

        using var context = new AppDbContext();
        if (_isEdit && _admin != null)
        {
            var existing = await context.Admins.FindAsync(_admin.AdminId);
            if (existing == null) return;
            ApplyFlags(existing);
            if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
                existing.PasswordHash = BCrypt.Net.BCrypt.HashPassword(PasswordBox.Password);
        }
        else
        {
            if (await context.Admins.AnyAsync(a => a.Username == UsernameTextBox.Text.Trim()))
            {
                UiHelper.Warning("اسم المستخدم موجود مسبقاً");
                return;
            }
            var admin = new Admin
            {
                Username = UsernameTextBox.Text.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(PasswordBox.Password),
                CreatedDate = DateTime.Now
            };
            ApplyFlags(admin);
            context.Admins.Add(admin);
        }

        await context.SaveChangesAsync();
        UiHelper.Success("تم الحفظ بنجاح");
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
