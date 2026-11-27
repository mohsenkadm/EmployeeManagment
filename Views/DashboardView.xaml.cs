using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using EmployeeManagment.Data;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using EmployeeManagment.ViewModels;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace EmployeeManagment.Views;

public partial class DashboardView : UserControl
{
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private static readonly CultureInfo ArCulture = new("ar-IQ");

    // Chart containers are forced to LeftToRight in XAML so LiveCharts renders axes/legend correctly
    // inside the RightToLeft page; label arrays therefore keep chronological order (no reversal needed).
    private const float AxisTextSize = 14;
    private const float LegendTextSizeValue = 14;

    private static SolidColorPaint AxisLabelPaint() => new(SKColor.Parse("#334155"));

    private void ConfigureChartText()
    {
        foreach (var chart in new LiveChartsCore.SkiaSharpView.WPF.CartesianChart[] { AttendanceChart, PayrollChart, PointsChart })
        {
            chart.LegendPosition = LegendPosition.Bottom;
            chart.LegendTextPaint = AxisLabelPaint();
            chart.LegendTextSize = LegendTextSizeValue;
        }

        InstallmentsChart.LegendPosition = LegendPosition.Bottom;
        InstallmentsChart.LegendTextPaint = AxisLabelPaint();
        InstallmentsChart.LegendTextSize = LegendTextSizeValue;
    }

    public DashboardView()
    {
        InitializeComponent();
        ConfigureChartText();
        Loaded += async (_, _) =>
        {
            SetupHeader();
            await LoadDashboardAsync();
        };
        Unloaded += (_, _) => _clockTimer.Stop();
        _clockTimer.Tick += (_, _) => ClockText.Text = DateTime.Now.ToString("hh:mm:ss tt", ArCulture);
        _clockTimer.Start();
    }

    private void SetupHeader()
    {
        var admin = AuthService.CurrentAdmin;
        var name = admin?.FullName ?? "المستخدم";
        WelcomeText.Text = $"مرحباً، {name}";
        DateText.Text = DateTime.Now.ToString("dddd، d MMMM yyyy", ArCulture);
        ClockText.Text = DateTime.Now.ToString("hh:mm:ss tt", ArCulture);
        AvatarText.Text = string.IsNullOrWhiteSpace(name) ? "م" : name.Trim()[0].ToString();
    }

    private async Task LoadDashboardAsync()
    {
        using var context = new AppDbContext();
        var today = DateTime.Today;
        var weekStart = today.AddDays(-6);

        var employees = await context.Employees.AsNoTracking().ToListAsync();
        var todayAttendance = await context.Attendances.AsNoTracking()
            .Where(a => a.Date == today).ToListAsync();
        var weekAttendance = await context.Attendances.AsNoTracking()
            .Where(a => a.Date >= weekStart && a.Date <= today).ToListAsync();
        var payrollItems = await context.PayrollItems.AsNoTracking()
            .Include(p => p.Employee).Include(p => p.PayrollRun)
            .OrderByDescending(p => p.PayrollItemId).ToListAsync();
        var installments = await context.LoanInstallments.AsNoTracking()
            .Include(i => i.Loan)!.ThenInclude(l => l!.Employee)
            .ToListAsync();
        var pointLedgers = await context.PointLedgers.AsNoTracking()
            .Where(p => p.Year == today.Year).ToListAsync();
        var rewardPayouts = await context.AnnualRewardPayouts.AsNoTracking()
            .Where(p => p.Year == today.Year).ToListAsync();

        var present = todayAttendance.Count(a => !a.IsAbsent);
        var absent = todayAttendance.Count(a => a.IsAbsent);
        var late = todayAttendance.Count(a => !a.IsAbsent && a.LateMinutes > 0);
        var overdueInstallments = installments.Count(i => i.AmountPaid < i.AmountDue && i.DueDate.Date < today);
        var rewardsDue = rewardPayouts.Sum(r => Math.Max(0, r.TotalAmount - r.PaidAmount));

        StatEmployees.Text = employees.Count.ToString("N0");
        StatPresent.Text = present.ToString("N0");
        StatAbsent.Text = absent.ToString("N0");
        StatLate.Text = late.ToString("N0");
        StatPayrollTotal.Text = payrollItems.Sum(p => p.NetSalary).ToString("N0");
        StatPayrollPaid.Text = payrollItems.Sum(p => p.PaidAmount).ToString("N0");
        StatOverdueInstallments.Text = overdueInstallments.ToString("N0");
        StatRewardsDue.Text = rewardsDue.ToString("N0");

        BuildAttendanceChart(weekAttendance, weekStart, today);
        BuildPayrollChart(payrollItems);
        BuildPointsChart(pointLedgers, rewardPayouts);
        BuildInstallmentsChart(installments, today);

        RecentAttendanceGrid.ItemsSource = (await context.Attendances.AsNoTracking()
                .Include(a => a.Employee)
                .OrderByDescending(a => a.Date).ThenByDescending(a => a.AttendanceId)
                .Take(8).ToListAsync())
            .Select(a => new
            {
                Employee = a.Employee?.Name ?? "-",
                Status = a.IsAbsent ? "غائب" : a.LateMinutes > 0 ? "متأخر" : "حاضر",
                Date = a.Date.ToString("dd/MM")
            }).ToList();

        RecentPayrollGrid.ItemsSource = payrollItems.Take(8).Select(p => new
        {
            Employee = p.Employee?.Name ?? "-",
            Net = p.NetSalary.ToString("N0"),
            Paid = p.PaidAmount.ToString("N0")
        }).ToList();

        DueInstallmentsGrid.ItemsSource = installments
            .Where(i => i.AmountPaid < i.AmountDue)
            .OrderBy(i => i.DueDate)
            .Take(8)
            .Select(i => new
            {
                Employee = i.Loan?.Employee?.Name ?? "-",
                Remaining = i.Remaining.ToString("N0"),
                Status = i.DueDate.Date < today ? "متأخر" : i.DueDate.Date <= today.AddDays(7) ? "قريب" : "مستحق"
            }).ToList();

        NewEmployeesGrid.ItemsSource = employees
            .OrderByDescending(e => e.CreatedDate)
            .Take(8)
            .Select(e => new
            {
                e.Name,
                Salary = e.Salary.ToString("N0"),
                SalaryType = e.SalaryType == SalaryType.Monthly ? "شهري" : "أسبوعي",
                CreatedDate = e.CreatedDate.ToString("dd/MM/yyyy")
            }).ToList();
    }

    private void BuildAttendanceChart(List<Attendance> weekAttendance, DateTime weekStart, DateTime today)
    {
        var days = Enumerable.Range(0, 7).Select(i => weekStart.AddDays(i)).ToList();
        var presentValues = days.Select(d => (double)weekAttendance.Count(a => a.Date == d && !a.IsAbsent)).ToArray();
        var absentValues = days.Select(d => (double)weekAttendance.Count(a => a.Date == d && a.IsAbsent)).ToArray();
        var labels = days.Select(d => d.ToString("dd/MM")).ToArray();

        AttendanceChart.Series = new ISeries[]
        {
            new ColumnSeries<double>
            {
                Name = "حضور",
                Values = presentValues,
                Fill = new SolidColorPaint(SKColor.Parse("#10B981")),
                MaxBarWidth = 28
            },
            new ColumnSeries<double>
            {
                Name = "غياب",
                Values = absentValues,
                Fill = new SolidColorPaint(SKColor.Parse("#EF4444")),
                MaxBarWidth = 28
            }
        };
        AttendanceChart.XAxes = new[]
        {
            new Axis
            {
                Labels = labels,
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize
            }
        };
        AttendanceChart.YAxes = new[]
        {
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize
            }
        };
    }

    private void BuildPayrollChart(List<PayrollItem> payrollItems)
    {
        var months = Enumerable.Range(0, 6)
            .Select(i => DateTime.Today.AddMonths(-5 + i))
            .Select(d => new DateTime(d.Year, d.Month, 1))
            .ToList();

        var totals = months.Select(m =>
        {
            var next = m.AddMonths(1);
            return (double)payrollItems
                .Where(p => p.PayrollRun != null && p.PayrollRun.PeriodEnd >= m && p.PayrollRun.PeriodEnd < next)
                .Sum(p => p.NetSalary);
        }).ToArray();

        var paid = months.Select(m =>
        {
            var next = m.AddMonths(1);
            return (double)payrollItems
                .Where(p => p.PayrollRun != null && p.PayrollRun.PeriodEnd >= m && p.PayrollRun.PeriodEnd < next)
                .Sum(p => p.PaidAmount);
        }).ToArray();

        PayrollChart.Series = new ISeries[]
        {
            new LineSeries<double>
            {
                Name = "صافي موزع",
                Values = totals,
                Stroke = new SolidColorPaint(SKColor.Parse("#2563EB")) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 8,
                GeometryStroke = new SolidColorPaint(SKColor.Parse("#2563EB")) { StrokeThickness = 3 }
            },
            new LineSeries<double>
            {
                Name = "مدفوع",
                Values = paid,
                Stroke = new SolidColorPaint(SKColor.Parse("#10B981")) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 8,
                GeometryStroke = new SolidColorPaint(SKColor.Parse("#10B981")) { StrokeThickness = 3 }
            }
        };
        PayrollChart.XAxes = new[]
        {
            new Axis
            {
                Labels = months.Select(m => m.ToString("MMM", ArCulture)).ToArray(),
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize
            }
        };
        PayrollChart.YAxes = new[]
        {
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize,
                Labeler = value => value.ToString("N0")
            }
        };
    }

    private void BuildPointsChart(List<PointLedger> ledgers, List<AnnualRewardPayout> rewards)
    {
        var months = Enumerable.Range(0, 6)
            .Select(i => DateTime.Today.AddMonths(-5 + i))
            .Select(d => new DateTime(d.Year, d.Month, 1))
            .ToList();

        var points = months.Select(m =>
        {
            var next = m.AddMonths(1);
            return (double)ledgers.Where(p => p.CreatedAt >= m && p.CreatedAt < next).Sum(p => p.SignedPoints);
        }).ToArray();

        var rewardAmounts = months.Select(m =>
        {
            var next = m.AddMonths(1);
            return (double)rewards.Where(r => r.CalculatedAt >= m && r.CalculatedAt < next).Sum(r => r.TotalAmount);
        }).ToArray();

        PointsChart.Series = new ISeries[]
        {
            new ColumnSeries<double>
            {
                Name = "النقاط",
                Values = points,
                Fill = new SolidColorPaint(SKColor.Parse("#6366F1")),
                MaxBarWidth = 26
            },
            new LineSeries<double>
            {
                Name = "المكافآت",
                Values = rewardAmounts,
                Stroke = new SolidColorPaint(SKColor.Parse("#F59E0B")) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 7,
                ScalesYAt = 1
            }
        };
        PointsChart.XAxes = new[]
        {
            new Axis
            {
                Labels = months.Select(m => m.ToString("MMM", ArCulture)).ToArray(),
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize
            }
        };
        PointsChart.YAxes = new[]
        {
            new Axis
            {
                Name = "نقاط",
                MinLimit = 0,
                NamePaint = AxisLabelPaint(),
                NameTextSize = AxisTextSize,
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize
            },
            new Axis
            {
                Name = "مكافآت",
                MinLimit = 0,
                Position = AxisPosition.End,
                NamePaint = AxisLabelPaint(),
                NameTextSize = AxisTextSize,
                LabelsPaint = AxisLabelPaint(),
                TextSize = AxisTextSize,
                Labeler = v => v.ToString("N0")
            }
        };
    }

    private void BuildInstallmentsChart(List<LoanInstallment> installments, DateTime today)
    {
        var paid = installments.Count(i => i.AmountPaid >= i.AmountDue);
        var overdue = installments.Count(i => i.AmountPaid < i.AmountDue && i.DueDate.Date < today);
        var due = installments.Count(i => i.AmountPaid < i.AmountDue && i.DueDate.Date >= today);

        InstallmentsChart.Series = new ISeries[]
        {
            new PieSeries<double> { Name = "مسددة", Values = new[] { (double)paid }, Fill = new SolidColorPaint(SKColor.Parse("#10B981")),
                DataLabelsPaint = new SolidColorPaint(SKColors.White), DataLabelsSize = 14, DataLabelsPosition = PolarLabelsPosition.Middle },
            new PieSeries<double> { Name = "متأخرة", Values = new[] { (double)Math.Max(overdue, 0) }, Fill = new SolidColorPaint(SKColor.Parse("#EF4444")),
                DataLabelsPaint = new SolidColorPaint(SKColors.White), DataLabelsSize = 14, DataLabelsPosition = PolarLabelsPosition.Middle },
            new PieSeries<double> { Name = "مستحقة", Values = new[] { (double)Math.Max(due, 0) }, Fill = new SolidColorPaint(SKColor.Parse("#F59E0B")),
                DataLabelsPaint = new SolidColorPaint(SKColors.White), DataLabelsSize = 14, DataLabelsPosition = PolarLabelsPosition.Middle }
        };
    }

    private MainViewModel? ShellVm =>
        Window.GetWindow(this)?.DataContext as MainViewModel;

    private void GoEmployees_Click(object sender, RoutedEventArgs e) => ShellVm?.NavigateEmployees();
    private void GoAttendance_Click(object sender, RoutedEventArgs e) => ShellVm?.NavigateAttendance();
    private void GoPayroll_Click(object sender, RoutedEventArgs e) => ShellVm?.NavigatePayroll();
    private void GoLoans_Click(object sender, RoutedEventArgs e) => ShellVm?.NavigateLoans();
    private void GoRewards_Click(object sender, RoutedEventArgs e) => ShellVm?.NavigateRewards();

    private void GoEmployees_Click(object sender, MouseButtonEventArgs e) => ShellVm?.NavigateEmployees();
    private void GoAttendance_Click(object sender, MouseButtonEventArgs e) => ShellVm?.NavigateAttendance();
    private void GoPayroll_Click(object sender, MouseButtonEventArgs e) => ShellVm?.NavigatePayroll();
    private void GoLoans_Click(object sender, MouseButtonEventArgs e) => ShellVm?.NavigateLoans();
    private void GoRewards_Click(object sender, MouseButtonEventArgs e) => ShellVm?.NavigateRewards();

    private void Notifications_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("عرض الإشعارات والتنبيهات المالية من لوحة التحكم.", "الإشعارات",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
