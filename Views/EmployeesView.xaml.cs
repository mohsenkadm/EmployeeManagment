using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class EmployeesView : UserControl
{
    private int _page = 1;
    private int _pageSize = 25;
    private int _totalCount;

    public EmployeesView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadEmployeesAsync();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e) { }

    private async Task LoadEmployeesAsync()
    {
        using var context = new AppDbContext();
        var query = context.Employees.AsQueryable();
        var search = SearchBox.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(e => e.Name.Contains(search) || e.PhoneNumber.Contains(search) || e.WorkAddress.Contains(search));
        }

        var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (status == "active") query = query.Where(e => e.IsActive);
        if (status == "inactive") query = query.Where(e => !e.IsActive);

        _totalCount = await query.CountAsync();
        var items = await query.OrderByDescending(e => e.EmployeeId).ApplyPaging(_page, _pageSize).ToListAsync();
        EmployeesDataGrid.ItemsSource = items;

        var all = await context.Employees.AsNoTracking().ToListAsync();
        StatTotal.Text = all.Count.ToString();
        StatActive.Text = all.Count(e => e.IsActive).ToString();
        StatInactive.Text = all.Count(e => !e.IsActive).ToString();
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        StatNew.Text = all.Count(e => e.CreatedDate >= monthStart).ToString();
        TotalCountText.Text = $"الإجمالي: {_totalCount}";
        PageInfoText.Text = $"صفحة {_page} من {Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize))}";
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _page = 1;
        await LoadEmployeesAsync();
    }

    private async void Filter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _page = 1;
        await LoadEmployeesAsync();
    }

    private async void Apply_Click(object sender, RoutedEventArgs e) { _page = 1; await LoadEmployeesAsync(); }
    private async void Clear_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        StatusFilter.SelectedIndex = 0;
        _page = 1;
        await LoadEmployeesAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await LoadEmployeesAsync();

    private async void AddEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Has(AppPermission.AddEmployee)) { UiHelper.Warning("ليس لديك صلاحية"); return; }
        var dialog = new EmployeeDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadEmployeesAsync();
    }

    private async void EditEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Employee employee })
        {
            var dialog = new EmployeeDialog(employee) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() == true) await LoadEmployeesAsync();
        }
    }

    private async void DeleteEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Employee employee }) return;
        try
        {
            PermissionService.Require(AppPermission.DeleteEmployee);
            if (!UiHelper.Confirm($"حذف الموظف '{employee.Name}'؟")) return;
            using var context = new AppDbContext();
            context.Employees.Remove(employee);
            await context.SaveChangesAsync();
            await AuditService.LogAsync("Delete", "Employee", employee.EmployeeId, employee.Name);
            UiHelper.Success("تم الحذف");
            await LoadEmployeesAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_page <= 1) return;
        _page--;
        await LoadEmployeesAsync();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        var pages = Math.Max(1, (int)Math.Ceiling(_totalCount / (double)_pageSize));
        if (_page >= pages) return;
        _page++;
        await LoadEmployeesAsync();
    }

    private async void PageSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (PageSizeCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out var size))
        {
            _pageSize = size;
            _page = 1;
            await LoadEmployeesAsync();
        }
    }
}
