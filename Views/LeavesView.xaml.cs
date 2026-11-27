using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class LeavesView : UserControl
{
    private List<LeaveRow> _allRows = new();

    public LeavesView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadLeavesAsync();
    }

    private async Task LoadLeavesAsync()
    {
        using var context = new AppDbContext();
        var leaves = await context.Leaves
            .AsNoTracking()
            .Include(l => l.Employee)
            .OrderByDescending(l => l.StartDate)
            .ToListAsync();

        _allRows = leaves.Select(l => new LeaveRow
        {
            LeaveId = l.LeaveId,
            EmployeeName = l.Employee?.Name ?? "-",
            LeaveType = l.LeaveType,
            LeaveTypeText = LeaveTypeLabel(l.LeaveType),
            StartDate = l.StartDate,
            EndDate = l.EndDate,
            TotalDays = l.TotalDays,
            IsApproved = l.IsApproved,
            StatusText = l.IsApproved ? "معتمدة" : "بانتظار الاعتماد",
            Reason = l.Reason ?? ""
        }).ToList();

        UpdateStats();
        ApplyFilters();
    }

    private void UpdateStats()
    {
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        StatTotal.Text = _allRows.Count.ToString("N0");
        StatApproved.Text = _allRows.Count(r => r.IsApproved).ToString("N0");
        StatPending.Text = _allRows.Count(r => !r.IsApproved).ToString("N0");
        StatDaysMonth.Text = _allRows
            .Where(r => r.StartDate < monthEnd && r.EndDate >= monthStart)
            .Sum(r => r.TotalDays)
            .ToString("N0");
    }

    private void ApplyFilters()
    {
        // SelectionChanged can fire during InitializeComponent before all named controls exist
        if (SearchBox == null || TypeFilter == null || StatusFilter == null ||
            FromDateFilter == null || ToDateFilter == null || LeavesDataGrid == null || ResultCountText == null)
            return;

        IEnumerable<LeaveRow> query = _allRows;

        var search = SearchBox.Text?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(r =>
                r.EmployeeName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.Reason.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (TypeFilter.SelectedItem is ComboBoxItem typeItem &&
            typeItem.Tag?.ToString() is { } typeTag &&
            typeTag != "all" &&
            Enum.TryParse<LeaveType>(typeTag, out var leaveType))
        {
            query = query.Where(r => r.LeaveType == leaveType);
        }

        if (StatusFilter.SelectedItem is ComboBoxItem statusItem &&
            statusItem.Tag?.ToString() is { } statusTag &&
            statusTag != "all")
        {
            query = statusTag == "approved"
                ? query.Where(r => r.IsApproved)
                : query.Where(r => !r.IsApproved);
        }

        if (FromDateFilter.SelectedDate is DateTime from)
            query = query.Where(r => r.EndDate.Date >= from.Date);

        if (ToDateFilter.SelectedDate is DateTime to)
            query = query.Where(r => r.StartDate.Date <= to.Date);

        var list = query.ToList();
        LeavesDataGrid.ItemsSource = list;
        ResultCountText.Text = $"{list.Count:N0} نتيجة";
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        ApplyFilters();
    }

    private void ClearFilters_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        TypeFilter.SelectedIndex = 0;
        StatusFilter.SelectedIndex = 0;
        FromDateFilter.SelectedDate = null;
        ToDateFilter.SelectedDate = null;
        ApplyFilters();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadLeavesAsync();

    private async void AddLeave_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new LeaveDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await LoadLeavesAsync();
    }

    private async void EditLeave_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int leaveId }) return;

        using var context = new AppDbContext();
        var leave = await context.Leaves.FirstOrDefaultAsync(l => l.LeaveId == leaveId);
        if (leave == null) return;

        var dialog = new LeaveDialog(leave) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await LoadLeavesAsync();
    }

    private async void DeleteLeave_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int leaveId }) return;

        var result = MessageBox.Show(
            "هل أنت متأكد من حذف هذه الإجازة؟",
            "تأكيد الحذف",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        using var context = new AppDbContext();
        var leave = await context.Leaves.FirstOrDefaultAsync(l => l.LeaveId == leaveId);
        if (leave == null) return;

        context.Leaves.Remove(leave);
        await context.SaveChangesAsync();
        await LoadLeavesAsync();
        MessageBox.Show("تم الحذف بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string LeaveTypeLabel(LeaveType type) => type switch
    {
        LeaveType.Sick => "مرضية",
        LeaveType.Annual => "سنوية",
        LeaveType.Emergency => "طارئة",
        LeaveType.Unpaid => "بدون راتب",
        _ => type.ToString()
    };

    private sealed class LeaveRow
    {
        public int LeaveId { get; set; }
        public string EmployeeName { get; set; } = "";
        public LeaveType LeaveType { get; set; }
        public string LeaveTypeText { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalDays { get; set; }
        public bool IsApproved { get; set; }
        public string StatusText { get; set; } = "";
        public string Reason { get; set; } = "";
    }
}
