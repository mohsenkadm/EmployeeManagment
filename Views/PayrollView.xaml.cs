using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class PayrollView : UserControl
{
    private readonly PayrollService _payrollService = new();

    public PayrollView()
    {
        InitializeComponent();
        var today = DateTime.Today;
        FromDate.SelectedDate = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Saturday - 7);
        if (FromDate.SelectedDate > today) FromDate.SelectedDate = today.AddDays(-6);
        ToDate.SelectedDate = today;
        Loaded += async (_, _) => await LoadItemsAsync();
    }

    private PayrollPeriodType GetPeriodType()
        => (PeriodTypeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "Monthly"
            ? PayrollPeriodType.Monthly
            : PayrollPeriodType.Weekly;

    private async void Preview_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!FromDate.SelectedDate.HasValue || !ToDate.SelectedDate.HasValue)
            {
                UiHelper.Warning("حدد الفترة");
                return;
            }
            var items = await _payrollService.PreviewAsync(GetPeriodType(), FromDate.SelectedDate.Value, ToDate.SelectedDate.Value);
            PreviewGrid.ItemsSource = items;
            StatTotal.Text = items.Sum(i => i.NetSalary).ToString("N0");
            StatusText.Text = $"معاينة: {items.Count} موظف";
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void Distribute_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!FromDate.SelectedDate.HasValue || !ToDate.SelectedDate.HasValue)
            {
                UiHelper.Warning("حدد الفترة");
                return;
            }

            var periodType = GetPeriodType();
            var from = FromDate.SelectedDate.Value;
            var to = ToDate.SelectedDate.Value;
            var preview = await _payrollService.PreviewAsync(periodType, from, to);
            if (preview.Count == 0)
            {
                UiHelper.Warning("لا يوجد موظفون مطابقون لهذه الفترة");
                return;
            }

            PreviewGrid.ItemsSource = preview;
            StatTotal.Text = preview.Sum(i => i.NetSalary).ToString("N0");

            var periodLabel = $"{(periodType == PayrollPeriodType.Weekly ? "أسبوعي" : "شهري")} — من {from:dd/MM/yyyy} إلى {to:dd/MM/yyyy}";
            var dialog = new PayrollDistributeDialog(preview, periodLabel) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true) return;

            var run = await _payrollService.DistributeAsync(periodType, from, to, dialog.SelectedEmployeeIds);
            UiHelper.Success($"تم التوزيع بنجاح (رقم {run.PayrollRunId}) لـ {dialog.SelectedEmployeeIds.Count} موظف — مع اعتماد خصم التأخير والساعات الإضافية");
            await LoadItemsAsync();
            Preview_Click(sender, e);
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async Task LoadItemsAsync()
    {
        using var context = new AppDbContext();
        var items = await context.PayrollItems
            .Include(i => i.Employee)
            .Include(i => i.PayrollRun)
            .OrderByDescending(i => i.PayrollItemId)
            .Take(200)
            .ToListAsync();
        ItemsGrid.ItemsSource = items;
        StatDistributed.Text = items.Sum(i => i.NetSalary).ToString("N0");
        StatPaid.Text = items.Sum(i => i.PaidAmount).ToString("N0");
        StatRemaining.Text = items.Sum(i => i.Remaining).ToString("N0");
        if (StatTotal.Text == "0")
            StatTotal.Text = items.Sum(i => i.NetSalary).ToString("N0");
    }

    private async void LoadRuns_Click(object sender, RoutedEventArgs e) => await LoadItemsAsync();

    private async void PaySalary_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PayrollItem item }) return;
        try
        {
            var dialog = new PaymentDialog(item.Employee?.Name ?? $"موظف #{item.EmployeeId}",
                item.NetSalary, item.PaidAmount, item.Remaining)
            { Owner = Window.GetWindow(this) };

            if (dialog.ShowDialog() != true) return;
            await _payrollService.PaySalaryAsync(item.PayrollItemId, dialog.PaymentAmount, dialog.PaymentDate, dialog.Notes);
            UiHelper.Success("تم تسديد الراتب");
            await LoadItemsAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }
}
