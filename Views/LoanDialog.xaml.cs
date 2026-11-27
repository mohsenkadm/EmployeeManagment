using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class LoanDialog : Window
{
    private readonly Loan? _loan;
    private readonly bool _isEdit;
    private readonly LoanService _loanService = new();

    public LoanDialog(Loan? loan = null)
    {
        InitializeComponent();
        _loan = loan;
        _isEdit = loan != null;
        FirstDueDatePicker.SelectedDate = DateTime.Today.AddDays(7);
        LoanDatePicker.SelectedDate = DateTime.Today;
        LoadEmployees();
        if (_isEdit && _loan != null)
        {
            HeaderText.Text = "تعديل قرض";
            EditHint.Visibility = Visibility.Visible;
            LoadLoanData();
            EmployeeComboBox.IsEnabled = false;
            AmountTextBox.IsEnabled = false;
            LoanTypeComboBox.IsEnabled = false;
            InstallmentCountTextBox.IsEnabled = false;
            FirstDueDatePicker.IsEnabled = false;
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) { }

    private async void LoadEmployees()
    {
        using var context = new AppDbContext();
        var employees = await context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync();
        EmployeeComboBox.ItemsSource = employees;
        if (_loan != null)
            EmployeeComboBox.SelectedItem = employees.FirstOrDefault(e => e.EmployeeId == _loan.EmployeeId);
    }

    private void LoadLoanData()
    {
        if (_loan == null) return;
        AmountTextBox.Text = _loan.Amount.ToString();
        InstallmentCountTextBox.Text = (_loan.InstallmentCount > 0 ? _loan.InstallmentCount : _loan.InstallmentWeeks).ToString();
        NotesTextBox.Text = _loan.Notes;
        FirstDueDatePicker.SelectedDate = _loan.FirstDueDate == default ? _loan.LoanDate : _loan.FirstDueDate;
        LoanDatePicker.SelectedDate = _loan.LoanDate;
        foreach (ComboBoxItem item in LoanTypeComboBox.Items)
        {
            if (item.Tag?.ToString() == _loan.LoanType.ToString() ||
                (_loan.LoanType == LoanType.Installment && item.Tag?.ToString() == "Monthly"))
            {
                LoanTypeComboBox.SelectedItem = item;
                break;
            }
        }
    }

    private void LoanTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_isEdit && _loan != null)
            {
                using var context = new AppDbContext();
                var existing = await context.Loans.FindAsync(_loan.LoanId);
                if (existing != null)
                {
                    existing.Notes = NotesTextBox.Text.Trim();
                    await context.SaveChangesAsync();
                }
                UiHelper.Success("تم تحديث الملاحظات");
                DialogResult = true;
                Close();
                return;
            }

            if (EmployeeComboBox.SelectedItem == null) { UiHelper.Warning("اختر الموظف"); return; }
            if (!decimal.TryParse(AmountTextBox.Text, out var amount) || amount <= 0) { UiHelper.Warning("مبلغ غير صالح"); return; }
            if (!int.TryParse(InstallmentCountTextBox.Text, out var count) || count <= 0) { UiHelper.Warning("عدد أقساط غير صالح"); return; }

            var type = LoanType.Weekly;
            if (LoanTypeComboBox.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "Monthly")
                type = LoanType.Monthly;

            await _loanService.CreateLoanAsync(new Loan
            {
                EmployeeId = ((Employee)EmployeeComboBox.SelectedItem).EmployeeId,
                Amount = amount,
                LoanType = type,
                InstallmentCount = count,
                FirstDueDate = FirstDueDatePicker.SelectedDate ?? DateTime.Today.AddDays(7),
                LoanDate = LoanDatePicker.SelectedDate ?? DateTime.Today,
                Notes = NotesTextBox.Text.Trim()
            });

            UiHelper.Success("تم إنشاء القرض وجدول الأقساط");
            DialogResult = true;
            Close();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
