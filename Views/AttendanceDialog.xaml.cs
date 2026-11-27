using System.Windows;
using System.Windows.Media.Animation;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class AttendanceDialog : Window
{
    private readonly Attendance? _attendance;
    private readonly bool _isEdit;
    private readonly AttendanceService _service = new();

    public AttendanceDialog(Attendance? attendance = null)
    {
        InitializeComponent();
        _attendance = attendance;
        _isEdit = attendance != null;
        LoadEmployees();
        if (_isEdit && _attendance != null)
        {
            HeaderText.Text = "تعديل بيانات الحضور";
            LoadAttendanceData();
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (FindResource("FadeInAnimation") is Storyboard storyboard)
            storyboard.Begin(this);
    }

    private async void LoadEmployees()
    {
        using var context = new AppDbContext();
        var employees = await context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync();
        EmployeeComboBox.ItemsSource = employees;
        if (_attendance != null)
            EmployeeComboBox.SelectedItem = employees.FirstOrDefault(e => e.EmployeeId == _attendance.EmployeeId);
    }

    private void LoadAttendanceData()
    {
        if (_attendance == null) return;
        DatePicker.SelectedDate = _attendance.Date;
        CheckInTextBox.Text = _attendance.CheckInTime?.ToString("HH:mm") ?? "";
        CheckOutTextBox.Text = _attendance.CheckOutTime?.ToString("HH:mm") ?? "";
        ExtraHoursTextBox.Text = _attendance.ExtraHours.ToString();
        LateMinutesTextBox.Text = _attendance.LateMinutes.ToString();
        IsAbsentCheckBox.IsChecked = _attendance.IsAbsent;
        NotesTextBox.Text = _attendance.Notes;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInputs()) return;

        try
        {
            var model = _isEdit && _attendance != null
                ? new Attendance { AttendanceId = _attendance.AttendanceId }
                : new Attendance();

            if (_isEdit && _attendance != null)
            {
                using var context = new AppDbContext();
                var existing = await context.Attendances.AsNoTracking()
                    .FirstAsync(a => a.AttendanceId == _attendance.AttendanceId);
                model = existing;
            }

            model.EmployeeId = ((Employee)EmployeeComboBox.SelectedItem).EmployeeId;
            model.Date = DatePicker.SelectedDate!.Value.Date;
            model.IsAbsent = IsAbsentCheckBox.IsChecked ?? false;
            model.Notes = NotesTextBox.Text.Trim();

            if (!model.IsAbsent)
            {
                if (TimeSpan.TryParse(CheckInTextBox.Text, out var checkIn))
                    model.CheckInTime = model.Date.Add(checkIn);
                if (TimeSpan.TryParse(CheckOutTextBox.Text, out var checkOut))
                    model.CheckOutTime = model.Date.Add(checkOut);
            }
            else
            {
                model.CheckInTime = null;
                model.CheckOutTime = null;
            }

            await _service.SaveAsync(model);
            UiHelper.Success("تم الحفظ بنجاح — تم احتساب التأخير والعمل الإضافي تلقائياً");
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
        if (EmployeeComboBox.SelectedItem == null)
        {
            UiHelper.Warning("الرجاء اختيار الموظف");
            return false;
        }
        if (!DatePicker.SelectedDate.HasValue)
        {
            UiHelper.Warning("الرجاء اختيار التاريخ");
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
