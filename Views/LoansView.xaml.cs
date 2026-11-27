using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class LoansView : UserControl
{
    private readonly LoanService _loanService = new();
    private int _page = 1;
    private int _pageSize = 25;
    private int _totalCount;

    public LoansView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        using var context = new AppDbContext();
        var loanQuery = context.Loans.Include(l => l.Employee).AsQueryable();
        var search = SearchBox.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            loanQuery = loanQuery.Where(l => l.Employee!.Name.Contains(search));

        var type = (TypeFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (type == "Weekly") loanQuery = loanQuery.Where(l => l.LoanType == LoanType.Weekly);
        if (type == "Monthly") loanQuery = loanQuery.Where(l => l.LoanType == LoanType.Monthly || l.LoanType == LoanType.Installment);

        var loans = await loanQuery.OrderByDescending(l => l.LoanDate).ToListAsync();
        LoansDataGrid.ItemsSource = loans;

        var instQuery = context.LoanInstallments
            .Include(i => i.Loan)!.ThenInclude(l => l!.Employee)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            instQuery = instQuery.Where(i => i.Loan!.Employee!.Name.Contains(search));
        if (type == "Weekly")
            instQuery = instQuery.Where(i => i.Loan!.LoanType == LoanType.Weekly);
        if (type == "Monthly")
            instQuery = instQuery.Where(i => i.Loan!.LoanType == LoanType.Monthly || i.Loan!.LoanType == LoanType.Installment);

        var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (status != null && status != "all" && Enum.TryParse<InstallmentStatus>(status, out var st))
            instQuery = instQuery.Where(i => i.Status == st);

        // refresh overdue statuses in memory for display
        var allInst = await instQuery.ToListAsync();
        foreach (var i in allInst.Where(i => i.AmountPaid < i.AmountDue && i.DueDate.Date < DateTime.Today && i.Status != InstallmentStatus.Overdue))
            i.Status = InstallmentStatus.Overdue;

        _totalCount = allInst.Count;
        InstallmentsGrid.ItemsSource = allInst.OrderBy(i => i.DueDate).Skip((_page - 1) * _pageSize).Take(_pageSize).ToList();

        StatLoans.Text = loans.Sum(l => l.Amount).ToString("N0");
        StatDue.Text = allInst.Count(i => i.Status is InstallmentStatus.Due or InstallmentStatus.PartiallyPaid).ToString();
        StatOverdue.Text = allInst.Count(i => i.Status == InstallmentStatus.Overdue || (i.AmountPaid < i.AmountDue && i.DueDate.Date < DateTime.Today)).ToString();
        StatRemaining.Text = allInst.Sum(i => i.Remaining).ToString("N0");
        PageInfoText.Text = $"صفحة {_page} / {Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize))} — {_totalCount}";
    }

    private async void Filter_Changed(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _page = 1;
        await LoadAsync();
    }

    private async void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _page = 1;
        await LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void AddLoan_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new LoanDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void EditLoan_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Loan loan })
        {
            var dialog = new LoanDialog(loan) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() == true) await LoadAsync();
        }
    }

    private async void DeleteLoan_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Loan loan }) return;
        if (!UiHelper.Confirm("حذف القرض وجميع أقساطه؟")) return;
        try
        {
            using var context = new AppDbContext();
            var entity = await context.Loans.Include(l => l.Installments).Include(l => l.Payments)
                .FirstAsync(l => l.LoanId == loan.LoanId);
            context.LoanPayments.RemoveRange(entity.Payments);
            context.LoanInstallments.RemoveRange(entity.Installments);
            context.Loans.Remove(entity);
            await context.SaveChangesAsync();
            await AuditService.LogAsync("Delete", "Loan", loan.LoanId, null);
            await LoadAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void PayInstallment_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: LoanInstallment installment }) return;
        try
        {
            var dialog = new PaymentDialog(installment.Loan?.Employee?.Name ?? "موظف",
                installment.AmountDue, installment.AmountPaid, installment.Remaining)
            { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true) return;
            await _loanService.PayInstallmentAsync(installment.InstallmentId, dialog.PaymentAmount, dialog.PaymentDate, dialog.Notes);
            UiHelper.Success("تم تسديد القسط");
            await LoadAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_page <= 1) return;
        _page--;
        await LoadAsync();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        var pages = Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize));
        if (_page >= pages) return;
        _page++;
        await LoadAsync();
    }

    private async void PageSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (PageSizeCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out var size))
        {
            _pageSize = size;
            _page = 1;
            await LoadAsync();
        }
    }
}
