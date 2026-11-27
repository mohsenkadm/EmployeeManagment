using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EmployeeManagment.ViewModels;
using MaterialDesignThemes.Wpf;

namespace EmployeeManagment;

public partial class MainWindow : Window
{
    private bool _collapsed;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.PropertyChanged += ViewModelOnPropertyChanged;
                HighlightActive(vm.CurrentPage);
                UpdateThemeButton(vm);
            }
        };
    }

    private void ViewModelOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
            HighlightActive(vm.CurrentPage);
        if (e.PropertyName == nameof(MainViewModel.ThemeToggleLabel))
            UpdateThemeButton(vm);
    }

    private void UpdateThemeButton(MainViewModel vm)
    {
        ThemeLabel.Text = vm.ThemeToggleLabel;
        ThemeIcon.Kind = Services.ThemeService.IsDark ? PackIconKind.WeatherSunny : PackIconKind.WeatherNight;
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        _collapsed = !_collapsed;
        SidebarColumn.Width = new GridLength(_collapsed ? 72 : 280);
        BrandPanel.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
        LblMain.Visibility = LblHr.Visibility = LblFinance.Visibility = LblSystem.Visibility =
            _collapsed ? Visibility.Collapsed : Visibility.Visible;

        ThemeLabel.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
        LogoutLabel.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;

        foreach (var child in NavPanel.Children)
        {
            if (child is Button btn)
            {
                btn.ToolTip = _collapsed ? btn.Tag : null;
                if (btn.Content is StackPanel sp)
                {
                    foreach (var spChild in sp.Children)
                    {
                        if (spChild is TextBlock tb)
                            tb.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
                    }
                }
            }
        }
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            HighlightActive(vm.CurrentPage);
    }

    private void HighlightActive(string page)
    {
        ResetNav(BtnDashboard);
        ResetNav(BtnEmployees);
        ResetNav(BtnAttendance);
        ResetNav(BtnLeaves);
        ResetNav(BtnPayroll);
        ResetNav(BtnLoans);
        ResetNav(BtnRewards);
        ResetNav(BtnReports);
        ResetNav(BtnSettings);
        ResetNav(BtnAdmins);

        Button? active = page switch
        {
            "Dashboard" => BtnDashboard,
            "Employees" => BtnEmployees,
            "Attendance" => BtnAttendance,
            "Leaves" => BtnLeaves,
            "Payroll" => BtnPayroll,
            "Loans" => BtnLoans,
            "Rewards" => BtnRewards,
            "Reports" => BtnReports,
            "Settings" => BtnSettings,
            "Admins" => BtnAdmins,
            _ => null
        };

        if (active != null)
        {
            active.Background = (Brush)FindResource("SidebarActiveBrush");
            active.Foreground = Brushes.White;
        }
    }

    private static void ResetNav(Button button)
    {
        button.Background = Brushes.Transparent;
        button.Foreground = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
    }
}
