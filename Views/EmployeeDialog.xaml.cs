using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;

namespace EmployeeManagment.Views;

public partial class EmployeeDialog : Window
{
    private readonly Employee? _employee;
    private readonly bool _isEdit;

    public EmployeeDialog(Employee? employee = null)
    {
        InitializeComponent();
        _employee = employee;
        _isEdit = employee != null;

        if (_isEdit && _employee != null)
        {
            HeaderText.Text = "تعديل بيانات الموظف";
            LoadEmployeeData();
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (FindResource("FadeInAnimation") is Storyboard storyboard)
            storyboard.Begin(this);
    }

    private void LoadEmployeeData()
    {
        if (_employee == null) return;
        NameTextBox.Text = _employee.Name;
        PhoneTextBox.Text = _employee.PhoneNumber;
        SalaryTextBox.Text = _employee.Salary.ToString();
        AddressTextBox.Text = _employee.WorkAddress;
        IsActiveCheckBox.IsChecked = _employee.IsActive;
        LateDeductionTextBox.Text = _employee.LateDeductionAmount.ToString();
        OvertimeTextBox.Text = _employee.OvertimeHourAmount.ToString();
        foreach (ComboBoxItem item in SalaryTypeCombo.Items)
        {
            if (item.Tag?.ToString() == _employee.SalaryType.ToString())
            {
                SalaryTypeCombo.SelectedItem = item;
                break;
            }
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInputs()) return;

        try
        {
            if (_isEdit)
                PermissionService.Require(AppPermission.EditEmployee);
            else
                PermissionService.Require(AppPermission.AddEmployee);

            var salaryType = SalaryType.Weekly;
            if (SalaryTypeCombo.SelectedItem is ComboBoxItem typeItem && typeItem.Tag?.ToString() == "Monthly")
                salaryType = SalaryType.Monthly;

            using var context = new AppDbContext();
            if (_isEdit && _employee != null)
            {
                var existing = await context.Employees.FindAsync(_employee.EmployeeId);
                if (existing != null)
                {
                    existing.Name = NameTextBox.Text.Trim();
                    existing.PhoneNumber = PhoneTextBox.Text.Trim();
                    existing.Salary = decimal.Parse(SalaryTextBox.Text);
                    existing.WorkAddress = AddressTextBox.Text.Trim();
                    existing.IsActive = IsActiveCheckBox.IsChecked ?? true;
                    existing.SalaryType = salaryType;
                    existing.LateDeductionAmount = decimal.Parse(LateDeductionTextBox.Text);
                    existing.OvertimeHourAmount = decimal.Parse(OvertimeTextBox.Text);
                }
            }
            else
            {
                context.Employees.Add(new Employee
                {
                    Name = NameTextBox.Text.Trim(),
                    PhoneNumber = PhoneTextBox.Text.Trim(),
                    Salary = decimal.Parse(SalaryTextBox.Text),
                    WorkAddress = AddressTextBox.Text.Trim(),
                    IsActive = IsActiveCheckBox.IsChecked ?? true,
                    SalaryType = salaryType,
                    LateDeductionAmount = decimal.Parse(LateDeductionTextBox.Text),
                    OvertimeHourAmount = decimal.Parse(OvertimeTextBox.Text),
                    CreatedDate = DateTime.Now
                });
            }

            await context.SaveChangesAsync();
            await AuditService.LogAsync(_isEdit ? "Update" : "Create", "Employee", _employee?.EmployeeId, NameTextBox.Text.Trim());
            UiHelper.Success("تم الحفظ بنجاح");
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.Handle(ex);
        }
    }

    private bool ValidateInputs()
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            UiHelper.Warning("الرجاء إدخال اسم الموظف");
            return false;
        }
        if (!decimal.TryParse(SalaryTextBox.Text, out var salary) || salary < 0)
        {
            UiHelper.Warning("الرجاء إدخال راتب صحيح");
            return false;
        }
        if (!decimal.TryParse(LateDeductionTextBox.Text, out _) || !decimal.TryParse(OvertimeTextBox.Text, out _))
        {
            UiHelper.Warning("قيم الخصم والإضافي غير صحيحة");
            return false;
        }
        return true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
