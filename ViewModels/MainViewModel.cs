using System.Windows.Input;
using EmployeeManagment.Helpers;
using EmployeeManagment.Services;
using EmployeeManagment.Views;

namespace EmployeeManagment.ViewModels;

public class MainViewModel : ViewModelBase
{
    private object? _currentView;
    private string _currentAdminName = string.Empty;
    private string _currentPage = "Dashboard";
    private string _adminInitials = "م";
    private bool _isSidebarCollapsed;

    public object? CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public string CurrentAdminName
    {
        get => _currentAdminName;
        set => SetProperty(ref _currentAdminName, value);
    }

    public string AdminInitials
    {
        get => _adminInitials;
        set => SetProperty(ref _adminInitials, value);
    }

    public string CurrentPage
    {
        get => _currentPage;
        set
        {
            if (SetProperty(ref _currentPage, value))
                OnPropertyChanged(nameof(SidebarWidth));
        }
    }

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        set
        {
            if (SetProperty(ref _isSidebarCollapsed, value))
                OnPropertyChanged(nameof(SidebarWidth));
        }
    }

    public double SidebarWidth => IsSidebarCollapsed ? 84 : 268;

    public bool IsDarkMode
    {
        get => ThemeService.IsDark;
        set
        {
            ThemeService.Apply(value);
            OnPropertyChanged(nameof(IsDarkMode));
            OnPropertyChanged(nameof(ThemeToggleLabel));
        }
    }

    public string ThemeToggleLabel => IsDarkMode ? "الوضع النهاري" : "الوضع الليلي";

    public ICommand NavigateToDashboardCommand { get; }
    public ICommand NavigateToEmployeesCommand { get; }
    public ICommand NavigateToAttendanceCommand { get; }
    public ICommand NavigateToLoansCommand { get; }
    public ICommand NavigateToLeavesCommand { get; }
    public ICommand NavigateToRewardsCommand { get; }
    public ICommand NavigateToReportsCommand { get; }
    public ICommand NavigateToPayrollCommand { get; }
    public ICommand NavigateToSettingsCommand { get; }
    public ICommand NavigateToAdminsCommand { get; }
    public ICommand ToggleSidebarCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand LogoutCommand { get; }

    public MainViewModel()
    {
        var admin = AuthService.CurrentAdmin;
        CurrentAdminName = admin?.FullName ?? "غير معروف";
        AdminInitials = string.IsNullOrWhiteSpace(CurrentAdminName) ? "م" : CurrentAdminName.Trim()[0].ToString();

        NavigateToDashboardCommand = new RelayCommand(_ => NavigateDashboard());
        NavigateToEmployeesCommand = new RelayCommand(_ => NavigateEmployees(),
            _ => AuthService.CurrentAdmin?.CanAccessEmployees ?? false);
        NavigateToAttendanceCommand = new RelayCommand(_ => NavigateAttendance(),
            _ => AuthService.CurrentAdmin?.CanAccessAttendance ?? false);
        NavigateToLoansCommand = new RelayCommand(_ => NavigateLoans(),
            _ => AuthService.CurrentAdmin?.CanAccessLoans ?? false);
        NavigateToLeavesCommand = new RelayCommand(_ => NavigateLeaves(),
            _ => AuthService.CurrentAdmin?.CanAccessLeaves ?? false);
        NavigateToRewardsCommand = new RelayCommand(_ => NavigateRewards(),
            _ => AuthService.CurrentAdmin?.CanAccessRewards ?? false);
        NavigateToReportsCommand = new RelayCommand(_ => NavigateReports(),
            _ => AuthService.CurrentAdmin?.CanAccessReports ?? false);
        NavigateToPayrollCommand = new RelayCommand(_ => NavigatePayroll(),
            _ => AuthService.CurrentAdmin?.CanAccessPayroll ?? false);
        NavigateToSettingsCommand = new RelayCommand(_ => NavigateSettings(),
            _ => AuthService.CurrentAdmin?.CanAccessSettings ?? false);
        NavigateToAdminsCommand = new RelayCommand(_ => NavigateAdmins(),
            _ => AuthService.CurrentAdmin?.CanManageAdmins ?? false);
        ToggleSidebarCommand = new RelayCommand(_ => IsSidebarCollapsed = !IsSidebarCollapsed);
        ToggleThemeCommand = new RelayCommand(_ => IsDarkMode = !IsDarkMode);
        LogoutCommand = new RelayCommand(_ => Logout());

        NavigateDashboard();
    }

    public void NavigateDashboard()
    {
        CurrentPage = "Dashboard";
        CurrentView = new DashboardView();
    }

    public void NavigateEmployees()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessEmployees ?? false)) return;
        CurrentPage = "Employees";
        CurrentView = new EmployeesView();
    }

    public void NavigateAttendance()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessAttendance ?? false)) return;
        CurrentPage = "Attendance";
        CurrentView = new AttendanceView();
    }

    public void NavigatePayroll()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessPayroll ?? false)) return;
        CurrentPage = "Payroll";
        CurrentView = new PayrollView();
    }

    public void NavigateLoans()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessLoans ?? false)) return;
        CurrentPage = "Loans";
        CurrentView = new LoansView();
    }

    public void NavigateLeaves()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessLeaves ?? false)) return;
        CurrentPage = "Leaves";
        CurrentView = new LeavesView();
    }

    public void NavigateRewards()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessRewards ?? false)) return;
        CurrentPage = "Rewards";
        CurrentView = new RewardsView();
    }

    public void NavigateReports()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessReports ?? false)) return;
        CurrentPage = "Reports";
        CurrentView = new ReportsView();
    }

    public void NavigateSettings()
    {
        if (!(AuthService.CurrentAdmin?.CanAccessSettings ?? false)) return;
        CurrentPage = "Settings";
        CurrentView = new SettingsView();
    }

    public void NavigateAdmins()
    {
        if (!(AuthService.CurrentAdmin?.CanManageAdmins ?? false)) return;
        CurrentPage = "Admins";
        CurrentView = new AdminsView();
    }

    private void Logout()
    {
        AuthService.Logout();
        var loginWindow = new LoginWindow();
        loginWindow.Show();
        System.Windows.Application.Current.MainWindow.Close();
    }
}
