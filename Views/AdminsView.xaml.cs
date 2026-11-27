using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class AdminsView : UserControl
{
    public AdminsView()
    {
        InitializeComponent();
        LoadAdmins();
    }

    private async void LoadAdmins()
    {
        using var context = new AppDbContext();
        var admins = await context.Admins.OrderBy(a => a.Username).ToListAsync();
        AdminsDataGrid.ItemsSource = admins;
    }

    private void AddAdmin_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AdminDialog();
        if (dialog.ShowDialog() == true)
        {
            LoadAdmins();
        }
    }

    private void EditAdmin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Admin admin)
        {
            var dialog = new AdminDialog(admin);
            if (dialog.ShowDialog() == true)
            {
                LoadAdmins();
            }
        }
    }

    private async void DeleteAdmin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Admin admin)
        {
            if (admin.AdminId == 1)
            {
                MessageBox.Show("لا يمكن حذف المدير الرئيسي", "تحذير", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"هل أنت متأكد من حذف المدير '{admin.Username}'؟",
                "تأكيد الحذف",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                using var context = new AppDbContext();
                context.Admins.Remove(admin);
                await context.SaveChangesAsync();
                LoadAdmins();
                MessageBox.Show("تم الحذف بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
