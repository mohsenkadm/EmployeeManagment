using System.Windows;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class PointEntryDialog : Window
{
    private readonly PointsService _pointsService = new();

    public PointEntryDialog()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        using var context = new AppDbContext();
        EmployeeCombo.ItemsSource = await context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync();
        TypeCombo.ItemsSource = await context.PointTypeDefinitions.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (EmployeeCombo.SelectedItem is not Employee emp || TypeCombo.SelectedItem is not PointTypeDefinition type)
            {
                UiHelper.Warning("اختر الموظف ونوع النقاط");
                return;
            }
            if (!int.TryParse(PointsBox.Text, out var pts) || pts <= 0)
            {
                UiHelper.Warning("عدد نقاط غير صالح");
                return;
            }
            await _pointsService.AddManualPointsAsync(emp.EmployeeId, type.PointTypeId, pts, ReasonBox.Text.Trim());
            UiHelper.Success("تم حفظ النقاط");
            DialogResult = true;
            Close();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
