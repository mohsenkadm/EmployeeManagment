using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class LeaveDialog : Window
{
    private readonly Leave? _leave;
    private readonly bool _isEdit;
    private bool _suppressDaysSync;
    private bool _updatingFromDays;

    public LeaveDialog(Leave? leave = null)
    {
        InitializeComponent();
        _leave = leave;
        _isEdit = leave != null;

        if (_isEdit)
            HeaderText.Text = "تعديل بيانات الإجازة";

        Loaded += async (_, _) =>
        {
            await LoadEmployeesAsync();
            if (_isEdit && _leave != null)
                LoadLeaveData();
            else
            {
                _suppressDaysSync = true;
                StartDatePicker.SelectedDate = DateTime.Today;
                EndDatePicker.SelectedDate = DateTime.Today.AddDays(1);
                _suppressDaysSync = false;
                RecalculateDaysFromDates();
            }
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (FindResource("FadeInAnimation") is Storyboard storyboard)
            storyboard.Begin(this);
    }

    private async Task LoadEmployeesAsync()
    {
        using var context = new AppDbContext();
        var employees = await context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive || (_leave != null && e.EmployeeId == _leave.EmployeeId))
            .OrderBy(e => e.Name)
            .ToListAsync();

        EmployeeComboBox.ItemsSource = employees;

        if (_leave != null)
            EmployeeComboBox.SelectedItem = employees.FirstOrDefault(e => e.EmployeeId == _leave.EmployeeId);
    }

    private void LoadLeaveData()
    {
        if (_leave == null) return;

        _suppressDaysSync = true;
        try
        {
            StartDatePicker.SelectedDate = _leave.StartDate.Date;
            EndDatePicker.SelectedDate = _leave.EndDate.Date;
            TotalDaysTextBox.Text = Math.Max(1, _leave.TotalDays).ToString();
            IsApprovedCheckBox.IsChecked = _leave.IsApproved;
            ReasonTextBox.Text = _leave.Reason ?? "";

            foreach (ComboBoxItem item in LeaveTypeComboBox.Items)
            {
                if (item.Tag?.ToString() == _leave.LeaveType.ToString())
                {
                    LeaveTypeComboBox.SelectedItem = item;
                    break;
                }
            }
        }
        finally
        {
            _suppressDaysSync = false;
        }

        // Ensure days match dates if stored value was stale
        if (StartDatePicker.SelectedDate is DateTime start &&
            EndDatePicker.SelectedDate is DateTime end)
        {
            var expected = Math.Max(1, (end.Date - start.Date).Days + 1);
            if (_leave.TotalDays <= 0)
                TotalDaysTextBox.Text = expected.ToString();
        }
    }

    private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressDaysSync || _updatingFromDays) return;
        RecalculateDaysFromDates();
    }

    private void TotalDaysTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressDaysSync || _updatingFromDays) return;
        if (!StartDatePicker.SelectedDate.HasValue) return;
        if (!int.TryParse(TotalDaysTextBox.Text.Trim(), out var days) || days < 1) return;

        _updatingFromDays = true;
        try
        {
            EndDatePicker.SelectedDate = StartDatePicker.SelectedDate.Value.Date.AddDays(days - 1);
        }
        finally
        {
            _updatingFromDays = false;
        }
    }

    private void RecalculateDaysFromDates()
    {
        if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
            return;

        var days = (EndDatePicker.SelectedDate.Value.Date - StartDatePicker.SelectedDate.Value.Date).Days + 1;
        _suppressDaysSync = true;
        try
        {
            TotalDaysTextBox.Text = Math.Max(1, days).ToString();
        }
        finally
        {
            _suppressDaysSync = false;
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInputs())
            return;

        using var context = new AppDbContext();

        if (_isEdit && _leave != null)
        {
            var existing = await context.Leaves.FindAsync(_leave.LeaveId);
            if (existing != null)
                UpdateLeaveData(existing);
        }
        else
        {
            var newLeave = new Leave();
            UpdateLeaveData(newLeave);
            context.Leaves.Add(newLeave);
        }

        await context.SaveChangesAsync();
        MessageBox.Show("تم الحفظ بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
        DialogResult = true;
        Close();
    }

    private void UpdateLeaveData(Leave leave)
    {
        leave.EmployeeId = ((Employee)EmployeeComboBox.SelectedItem).EmployeeId;
        leave.StartDate = StartDatePicker.SelectedDate!.Value.Date;
        leave.EndDate = EndDatePicker.SelectedDate!.Value.Date;
        leave.TotalDays = ResolveTotalDays();
        leave.IsApproved = IsApprovedCheckBox.IsChecked ?? false;
        leave.Reason = ReasonTextBox.Text.Trim();

        if (LeaveTypeComboBox.SelectedItem is ComboBoxItem item)
            leave.LeaveType = Enum.Parse<LeaveType>(item.Tag!.ToString()!);
    }

    private int ResolveTotalDays()
    {
        if (int.TryParse(TotalDaysTextBox.Text.Trim(), out var typed) && typed >= 1)
            return typed;

        var start = StartDatePicker.SelectedDate!.Value.Date;
        var end = EndDatePicker.SelectedDate!.Value.Date;
        return Math.Max(1, (end - start).Days + 1);
    }

    private bool ValidateInputs()
    {
        if (EmployeeComboBox.SelectedItem == null)
        {
            MessageBox.Show("الرجاء اختيار العامل", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!StartDatePicker.SelectedDate.HasValue || !EndDatePicker.SelectedDate.HasValue)
        {
            MessageBox.Show("الرجاء اختيار تاريخ البداية والنهاية", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (EndDatePicker.SelectedDate < StartDatePicker.SelectedDate)
        {
            MessageBox.Show("تاريخ النهاية يجب أن يكون بعد تاريخ البداية", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!int.TryParse(TotalDaysTextBox.Text.Trim(), out var days) || days < 1)
        {
            MessageBox.Show("الرجاء إدخال عدد أيام صحيح", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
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
