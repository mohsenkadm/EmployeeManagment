using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public class RosterItem : INotifyPropertyChanged
{
    private bool _isSelected;
    public int EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StatusText { get; set; } = "غير مسجّل";
    public bool IsRegistered { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public partial class AttendanceView : UserControl
{
    private readonly AttendanceService _attendanceService = new();
    private ObservableCollection<RosterItem> _roster = new();
    private int _page = 1;
    private int _pageSize = 25;
    private int _totalCount;

    public AttendanceView()
    {
        InitializeComponent();
        BulkDatePicker.SelectedDate = DateTime.Today;
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-30);
        ToDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) =>
        {
            await LoadRosterAsync();
            await LoadAttendanceAsync();
        };
    }

    private async Task LoadRosterAsync()
    {
        var day = BulkDatePicker.SelectedDate?.Date ?? DateTime.Today;
        using var context = new AppDbContext();
        var activeOnly = (ActiveFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString() != "all";
        var employeesQuery = context.Employees.AsQueryable();
        if (activeOnly) employeesQuery = employeesQuery.Where(e => e.IsActive);

        var search = SearchBox.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            employeesQuery = employeesQuery.Where(e => e.Name.Contains(search));

        var employees = await employeesQuery.OrderBy(e => e.Name).ToListAsync();
        var registered = await context.Attendances.Where(a => a.Date == day).ToListAsync();

        _roster = new ObservableCollection<RosterItem>(employees.Select(e =>
        {
            var att = registered.FirstOrDefault(a => a.EmployeeId == e.EmployeeId);
            return new RosterItem
            {
                EmployeeId = e.EmployeeId,
                Name = e.Name,
                IsRegistered = att != null,
                StatusText = att == null ? "غير مسجّل" : att.IsAbsent ? "غائب" : att.LateMinutes > 0 ? "متأخر" : "حاضر"
            };
        }));
        DailyRosterGrid.ItemsSource = _roster;

        var present = registered.Count(a => !a.IsAbsent);
        var absent = registered.Count(a => a.IsAbsent);
        var late = registered.Count(a => !a.IsAbsent && a.LateMinutes > 0);
        var totalActive = employees.Count(e => e.IsActive || !activeOnly);
        StatPresent.Text = present.ToString();
        StatAbsent.Text = absent.ToString();
        StatLate.Text = late.ToString();
        StatRate.Text = totalActive == 0 ? "0%" : $"{Math.Round(present * 100.0 / totalActive)}%";
    }

    private async Task LoadAttendanceAsync()
    {
        using var context = new AppDbContext();
        var query = context.Attendances.Include(a => a.Employee).AsQueryable();

        if (FromDatePicker.SelectedDate.HasValue)
            query = query.Where(a => a.Date >= FromDatePicker.SelectedDate.Value.Date);
        if (ToDatePicker.SelectedDate.HasValue)
            query = query.Where(a => a.Date <= ToDatePicker.SelectedDate.Value.Date);

        var search = HistorySearchBox.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Employee!.Name.Contains(search));

        _totalCount = await query.CountAsync();
        var items = await query.OrderByDescending(a => a.Date)
            .ApplyPaging(_page, _pageSize)
            .ToListAsync();

        AttendanceDataGrid.ItemsSource = items;
        TotalCountText.Text = $"الإجمالي: {_totalCount}";
        var pages = Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize));
        PageInfoText.Text = $"صفحة {_page} من {pages}";
    }

    private async void FilterChanged(object sender, RoutedEventArgs e) => await LoadRosterAsync();
    private async void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        await LoadRosterAsync();
    }

    private async void HistoryFilterChanged(object sender, TextChangedEventArgs e)
    {
        _page = 1;
        await LoadAttendanceAsync();
    }

    private async void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _page = 1;
        await LoadAttendanceAsync();
        await LoadRosterAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadRosterAsync();
        await LoadAttendanceAsync();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _roster.Where(r => !r.IsRegistered))
            item.IsSelected = true;
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _roster) item.IsSelected = false;
    }

    private async void BulkPresent_Click(object sender, RoutedEventArgs e)
    {
        await BulkMarkAsync(false);
    }

    private async void BulkAbsent_Click(object sender, RoutedEventArgs e)
    {
        await BulkMarkAsync(true);
    }

    private async Task BulkMarkAsync(bool isAbsent)
    {
        try
        {
            var ids = _roster.Where(r => r.IsSelected && !r.IsRegistered).Select(r => r.EmployeeId).ToList();
            if (ids.Count == 0)
            {
                UiHelper.Warning("حدد موظفين غير مسجّلين أولاً");
                return;
            }

            TimeSpan? checkIn = null;
            TimeSpan? checkOut = null;

            if (!isAbsent)
            {
                var hasIn = TryParseTime(BulkCheckInBox.Text, out var inTime);
                var hasOut = TryParseTime(BulkCheckOutBox.Text, out var outTime);
                if (!hasIn && !hasOut)
                {
                    UiHelper.Warning("قبل الحضور الجماعي حدد وقت الحضور أو وقت الانصراف (أو كليهما) بصيغة HH:mm");
                    return;
                }

                if (hasIn) checkIn = inTime;
                if (hasOut) checkOut = outTime;
                if (hasIn && hasOut && outTime <= inTime)
                {
                    UiHelper.Warning("وقت الانصراف يجب أن يكون بعد وقت الحضور");
                    return;
                }
            }

            var day = BulkDatePicker.SelectedDate?.Date ?? DateTime.Today;
            var result = await _attendanceService.BulkMarkAsync(ids, day, isAbsent, checkIn, checkOut);
            UiHelper.Success($"تم التسجيل: {result.SuccessCount}\nتم التخطي: {result.SkippedCount}");
            await LoadRosterAsync();
            await LoadAttendanceAsync();
        }
        catch (Exception ex)
        {
            UiHelper.Handle(ex);
        }
    }

    private static bool TryParseTime(string? text, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return TimeSpan.TryParse(text.Trim(), out time);
    }

    private async void AddAttendance_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AttendanceDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadRosterAsync();
            await LoadAttendanceAsync();
        }
    }

    private async void EditAttendance_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Attendance attendance })
        {
            var dialog = new AttendanceDialog(attendance) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() == true)
            {
                await LoadRosterAsync();
                await LoadAttendanceAsync();
            }
        }
    }

    private async void DeleteAttendance_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Attendance attendance }) return;
        if (!UiHelper.Confirm("هل أنت متأكد من حذف هذا السجل؟")) return;
        try
        {
            await _attendanceService.DeleteAsync(attendance.AttendanceId);
            UiHelper.Success("تم الحذف بنجاح");
            await LoadRosterAsync();
            await LoadAttendanceAsync();
        }
        catch (Exception ex)
        {
            UiHelper.Handle(ex);
        }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_page <= 1) return;
        _page--;
        await LoadAttendanceAsync();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        var pages = Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize));
        if (_page >= pages) return;
        _page++;
        await LoadAttendanceAsync();
    }

    private async void PageSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (PageSizeCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out var size))
        {
            _pageSize = size;
            _page = 1;
            await LoadAttendanceAsync();
        }
    }
}
