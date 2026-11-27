using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using ClosedXML.Excel;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace EmployeeManagment.Views;

public partial class ReportsView : UserControl
{
    private string _activeReport = "employees_all";
    private List<object> _rows = new();
    private bool _loading;

    public ReportsView()
    {
        InitializeComponent();
        FromDate.SelectedDate = DateTime.Today.AddDays(-30);
        ToDate.SelectedDate = DateTime.Today;
        var year = DateTime.Today.Year;
        YearCombo.ItemsSource = Enumerable.Range(year - 5, 11).ToList();
        YearCombo.SelectedItem = year;
    }

    private async void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (FindResource("SlideInAnimation") is Storyboard storyboard)
            storyboard.Begin(this);
        await LoadActiveReportAsync();
    }

    private async void MainTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Ignore SelectionChanged bubbled from inner tab controls
        if (!IsLoaded || !ReferenceEquals(e.Source, MainTabs)) return;
        await LoadActiveReportAsync();
    }

    private async void InnerTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || sender is not TabControl tab || !ReferenceEquals(e.Source, tab)) return;
        await LoadActiveReportAsync();
    }

    private void SyncActiveReportFromTabs()
    {
        var inner = MainTabs.SelectedIndex switch
        {
            0 => EmployeesInnerTabs.SelectedItem as TabItem,
            1 => AttendanceInnerTabs.SelectedItem as TabItem,
            2 => LoansInnerTabs.SelectedItem as TabItem,
            3 => LeavesInnerTabs.SelectedItem as TabItem,
            4 => RewardsInnerTabs.SelectedItem as TabItem,
            _ => null
        };

        if (inner?.Tag is string tag)
        {
            _activeReport = tag;
            ActiveReportTitle.Text = inner.Header?.ToString() ?? tag;
        }
    }

    private async void RefreshReport_Click(object sender, RoutedEventArgs e) => await LoadActiveReportAsync();

    private async void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        await LoadActiveReportAsync();
    }

    private async void ClearFilters_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;
        SearchBox.Text = "";
        FromDate.SelectedDate = DateTime.Today.AddDays(-30);
        ToDate.SelectedDate = DateTime.Today;
        YearCombo.SelectedItem = DateTime.Today.Year;
        StatusCombo.SelectedIndex = 0;
        _loading = false;
        await LoadActiveReportAsync();
    }

    private async Task LoadActiveReportAsync()
    {
        if (_loading) return;
        try
        {
            _loading = true;
            PermissionService.Require(AppPermission.ExportReports);
            SyncActiveReportFromTabs();
            ReportGrid.ItemsSource = null;
            ResultCountText.Text = "جاري التحميل...";

            using var context = new AppDbContext();
            var search = SearchBox.Text?.Trim() ?? "";
            var from = FromDate.SelectedDate?.Date;
            var to = ToDate.SelectedDate?.Date;
            var year = YearCombo.SelectedItem is int y ? y : DateTime.Today.Year;
            var status = (StatusCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "all";

            _rows = _activeReport switch
            {
                "employees_all" => await LoadEmployeesAsync(context, search, status),
                "employees_salaries" => await LoadSalariesAsync(context, search, status),
                "employees_payroll" => await LoadPayrollAsync(context, search, from, to),
                "att_full" => await LoadAttendanceAsync(context, search, from, to, absentOnly: false),
                "att_absent" => await LoadAttendanceAsync(context, search, from, to, absentOnly: true),
                "att_overtime" => await LoadOvertimeAsync(context, search, from, to),
                "att_late" => await LoadLateDeductionsAsync(context, search, from, to),
                "loans_all" => await LoadLoansAsync(context, search, unpaidOnly: false),
                "loans_unpaid" => await LoadLoansAsync(context, search, unpaidOnly: true),
                "loans_overdue" => await LoadOverdueInstallmentsAsync(context, search),
                "leaves_all" => await LoadLeavesAsync(context, search, from, to, status),
                "rewards_annual" => await LoadAnnualRewardsAsync(context, search, year),
                "rewards_by_type" => await LoadPointsByTypeAsync(context, search, year),
                "rewards_ledger" => await LoadPointLedgerAsync(context, search, year),
                "rewards_payouts" => await LoadRewardPayoutsAsync(context, search, year),
                _ => new List<object>()
            };

            ReportGrid.ItemsSource = _rows;
            ResultCountText.Text = $"{_rows.Count:N0} صف";
            UpdateStats();
        }
        catch (Exception ex)
        {
            UiHelper.Handle(ex);
        }
        finally
        {
            _loading = false;
        }
    }

    private void UpdateStats()
    {
        Stat1Label.Text = "عدد السجلات";
        Stat1Value.Text = _rows.Count.ToString("N0");

        switch (_activeReport)
        {
            case "employees_all":
            case "employees_salaries":
                Stat2Label.Text = "نشطون";
                Stat2Value.Text = _rows.OfType<EmpRow>().Count(r => r.نشط == "نعم").ToString("N0");
                Stat3Label.Text = "إجمالي الرواتب";
                Stat3Value.Text = _rows.OfType<EmpRow>().Sum(r => r.الراتب).ToString("N0");
                Stat4Label.Text = "متوسط الراتب";
                Stat4Value.Text = _rows.OfType<EmpRow>().DefaultIfEmpty().Average(r => r?.الراتب ?? 0).ToString("N0");
                break;
            case "employees_payroll":
                Stat2Label.Text = "صافي موزع";
                Stat2Value.Text = _rows.OfType<PayrollRow>().Sum(r => r.الصافي).ToString("N0");
                Stat3Label.Text = "مدفوع";
                Stat3Value.Text = _rows.OfType<PayrollRow>().Sum(r => r.المدفوع).ToString("N0");
                Stat4Label.Text = "خصم تأخير";
                Stat4Value.Text = _rows.OfType<PayrollRow>().Sum(r => r.خصم_التأخير).ToString("N0");
                break;
            case "att_full":
            case "att_absent":
                Stat2Label.Text = "حضور";
                Stat2Value.Text = _rows.OfType<AttRow>().Count(r => r.غائب == "لا").ToString("N0");
                Stat3Label.Text = "غياب";
                Stat3Value.Text = _rows.OfType<AttRow>().Count(r => r.غائب == "نعم").ToString("N0");
                Stat4Label.Text = "دقائق تأخير";
                Stat4Value.Text = _rows.OfType<AttRow>().Sum(r => r.دقائق_التأخير).ToString("N0");
                break;
            case "att_overtime":
            case "att_late":
                Stat2Label.Text = "ساعات إضافية";
                Stat2Value.Text = _rows.OfType<AttRow>().Sum(r => r.ساعات_إضافية).ToString("N1");
                Stat3Label.Text = "مكافأة إضافي";
                Stat3Value.Text = _rows.OfType<AttRow>().Sum(r => r.مكافأة_إضافي).ToString("N0");
                Stat4Label.Text = "خصم تأخير";
                Stat4Value.Text = _rows.OfType<AttRow>().Sum(r => r.خصم_التأخير).ToString("N0");
                break;
            case "loans_all":
            case "loans_unpaid":
                Stat2Label.Text = "إجمالي القروض";
                Stat2Value.Text = _rows.OfType<LoanRow>().Sum(r => r.المبلغ).ToString("N0");
                Stat3Label.Text = "مسدد";
                Stat3Value.Text = _rows.OfType<LoanRow>().Sum(r => r.المسدد).ToString("N0");
                Stat4Label.Text = "متبقي";
                Stat4Value.Text = _rows.OfType<LoanRow>().Sum(r => r.المتبقي).ToString("N0");
                break;
            case "loans_overdue":
                Stat2Label.Text = "مستحق";
                Stat2Value.Text = _rows.OfType<InstallmentRow>().Sum(r => r.المستحق).ToString("N0");
                Stat3Label.Text = "مدفوع";
                Stat3Value.Text = _rows.OfType<InstallmentRow>().Sum(r => r.المدفوع).ToString("N0");
                Stat4Label.Text = "متبقي";
                Stat4Value.Text = _rows.OfType<InstallmentRow>().Sum(r => r.المتبقي).ToString("N0");
                break;
            case "leaves_all":
                Stat2Label.Text = "معتمدة";
                Stat2Value.Text = _rows.OfType<LeaveRow>().Count(r => r.معتمدة == "نعم").ToString("N0");
                Stat3Label.Text = "أيام";
                Stat3Value.Text = _rows.OfType<LeaveRow>().Sum(r => r.الأيام).ToString("N0");
                Stat4Label.Text = "غير معتمدة";
                Stat4Value.Text = _rows.OfType<LeaveRow>().Count(r => r.معتمدة == "لا").ToString("N0");
                break;
            default:
                Stat2Label.Text = "مجموع النقاط/المبلغ";
                Stat2Value.Text = "—";
                Stat3Label.Text = "—";
                Stat3Value.Text = "—";
                Stat4Label.Text = "—";
                Stat4Value.Text = "—";
                if (_rows.OfType<RewardRow>().Any())
                {
                    Stat2Label.Text = "إجمالي المكافأة";
                    Stat2Value.Text = _rows.OfType<RewardRow>().Sum(r => r.المبلغ).ToString("N0");
                    Stat3Label.Text = "مدفوع";
                    Stat3Value.Text = _rows.OfType<RewardRow>().Sum(r => r.المدفوع).ToString("N0");
                    Stat4Label.Text = "متبقي";
                    Stat4Value.Text = _rows.OfType<RewardRow>().Sum(r => r.المتبقي).ToString("N0");
                }
                else if (_rows.OfType<PointRow>().Any())
                {
                    Stat2Label.Text = "إجمالي النقاط";
                    Stat2Value.Text = _rows.OfType<PointRow>().Sum(r => r.النقاط).ToString("N0");
                    Stat3Label.Text = "إضافة";
                    Stat3Value.Text = _rows.OfType<PointRow>().Where(r => r.النقاط > 0).Sum(r => r.النقاط).ToString("N0");
                    Stat4Label.Text = "خصم";
                    Stat4Value.Text = _rows.OfType<PointRow>().Where(r => r.النقاط < 0).Sum(r => r.النقاط).ToString("N0");
                }
                break;
        }
    }

    private async void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_rows.Count == 0)
            {
                UiHelper.Warning("لا توجد بيانات للتصدير");
                return;
            }

            PermissionService.Require(AppPermission.ExportReports);
            var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("التقرير");
            WriteObjectsToSheet(sheet, _rows);
            sheet.Columns().AdjustToContents();
            SaveWorkbook(workbook, $"تقرير_{_activeReport}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }
        catch (Exception ex)
        {
            UiHelper.Handle(ex);
        }
    }

    private static void WriteObjectsToSheet(IXLWorksheet sheet, IList rows)
    {
        if (rows.Count == 0) return;
        var type = rows[0]!.GetType();
        var props = type.GetProperties();
        for (var c = 0; c < props.Length; c++)
            sheet.Cell(1, c + 1).Value = props[c].Name.Replace('_', ' ');

        for (var r = 0; r < rows.Count; r++)
        {
            var item = rows[r]!;
            for (var c = 0; c < props.Length; c++)
            {
                var val = props[c].GetValue(item);
                sheet.Cell(r + 2, c + 1).Value = val?.ToString() ?? "";
            }
        }
    }

    private static void SaveWorkbook(XLWorkbook workbook, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Files|*.xlsx",
            FileName = defaultFileName
        };
        if (dialog.ShowDialog() == true)
        {
            workbook.SaveAs(dialog.FileName);
            UiHelper.Success("تم حفظ ملف Excel");
        }
    }

    #region Loaders

    private static async Task<List<object>> LoadEmployeesAsync(AppDbContext context, string search, string status)
    {
        var q = context.Employees.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => e.Name.Contains(search) || (e.PhoneNumber != null && e.PhoneNumber.Contains(search)));
        if (status == "active") q = q.Where(e => e.IsActive);
        if (status == "inactive") q = q.Where(e => !e.IsActive);

        return (await q.OrderBy(e => e.Name).ToListAsync())
            .Select(e => (object)new EmpRow
            {
                الرقم = e.EmployeeId,
                الاسم = e.Name,
                الهاتف = e.PhoneNumber ?? "",
                الراتب = e.Salary,
                نوع_الراتب = e.SalaryType == SalaryType.Monthly ? "شهري" : "أسبوعي",
                نشط = e.IsActive ? "نعم" : "لا"
            }).ToList();
    }

    private static async Task<List<object>> LoadSalariesAsync(AppDbContext context, string search, string status)
    {
        var rows = await LoadEmployeesAsync(context, search, status == "all" ? "active" : status);
        return rows;
    }

    private static async Task<List<object>> LoadPayrollAsync(AppDbContext context, string search, DateTime? from, DateTime? to)
    {
        var q = context.PayrollItems.AsNoTracking().Include(i => i.Employee).Include(i => i.PayrollRun).AsQueryable();
        if (from.HasValue) q = q.Where(i => i.PayrollRun!.PeriodEnd >= from);
        if (to.HasValue) q = q.Where(i => i.PayrollRun!.PeriodStart <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(i => i.PayrollItemId).Take(500).ToListAsync())
            .Select(i => (object)new PayrollRow
            {
                الموظف = i.Employee?.Name ?? "",
                من = i.PayrollRun?.PeriodStart.ToString("dd/MM/yyyy") ?? "",
                إلى = i.PayrollRun?.PeriodEnd.ToString("dd/MM/yyyy") ?? "",
                الأساسي = i.BaseSalary,
                خصم_التأخير = i.LateDeductions,
                إضافي = i.OvertimeBonuses,
                أقساط = i.LoanDeductions,
                الصافي = i.NetSalary,
                المدفوع = i.PaidAmount
            }).ToList();
    }

    private static async Task<List<object>> LoadAttendanceAsync(AppDbContext context, string search, DateTime? from, DateTime? to, bool absentOnly)
    {
        var q = context.Attendances.AsNoTracking().Include(a => a.Employee).AsQueryable();
        if (absentOnly) q = q.Where(a => a.IsAbsent);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync())
            .Select(a => (object)ToAttRow(a)).ToList();
    }

    private static async Task<List<object>> LoadOvertimeAsync(AppDbContext context, string search, DateTime? from, DateTime? to)
    {
        var q = context.Attendances.AsNoTracking().Include(a => a.Employee)
            .Where(a => a.ExtraHours > 0 || a.LateMinutes > 0);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync())
            .Select(a => (object)ToAttRow(a)).ToList();
    }

    private static async Task<List<object>> LoadLateDeductionsAsync(AppDbContext context, string search, DateTime? from, DateTime? to)
    {
        var q = context.Attendances.AsNoTracking().Include(a => a.Employee)
            .Where(a => a.LateDeductionValue > 0);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync())
            .Select(a => (object)ToAttRow(a)).ToList();
    }

    private static AttRow ToAttRow(Attendance a) => new()
    {
        التاريخ = a.Date.ToString("dd/MM/yyyy"),
        الموظف = a.Employee?.Name ?? "",
        الحضور = a.CheckInTime?.ToString("HH:mm") ?? "",
        الانصراف = a.CheckOutTime?.ToString("HH:mm") ?? "",
        غائب = a.IsAbsent ? "نعم" : "لا",
        دقائق_التأخير = a.LateMinutes,
        ساعات_إضافية = a.ExtraHours,
        خصم_التأخير = a.LateDeductionValue,
        مكافأة_إضافي = a.OvertimeBonusValue
    };

    private static async Task<List<object>> LoadLoansAsync(AppDbContext context, string search, bool unpaidOnly)
    {
        var q = context.Loans.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (unpaidOnly) q = q.Where(l => !l.IsFullyPaid);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(l => l.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(l => l.LoanDate).ToListAsync())
            .Select(l => (object)new LoanRow
            {
                الموظف = l.Employee?.Name ?? "",
                المبلغ = l.Amount,
                المسدد = l.PaidAmount,
                المتبقي = l.Amount - l.PaidAmount,
                النوع = l.LoanType == LoanType.Monthly ? "شهري" : "أسبوعي",
                التاريخ = l.LoanDate.ToString("dd/MM/yyyy"),
                مسدد = l.IsFullyPaid ? "نعم" : "لا"
            }).ToList();
    }

    private static async Task<List<object>> LoadOverdueInstallmentsAsync(AppDbContext context, string search)
    {
        var today = DateTime.Today;
        var q = context.LoanInstallments.AsNoTracking()
            .Include(i => i.Loan)!.ThenInclude(l => l!.Employee)
            .Where(i => i.AmountPaid < i.AmountDue && i.DueDate < today);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Loan!.Employee!.Name.Contains(search));

        return (await q.OrderBy(i => i.DueDate).ToListAsync())
            .Select(i => (object)new InstallmentRow
            {
                الموظف = i.Loan?.Employee?.Name ?? "",
                الاستحقاق = i.DueDate.ToString("dd/MM/yyyy"),
                المستحق = i.AmountDue,
                المدفوع = i.AmountPaid,
                المتبقي = i.AmountDue - i.AmountPaid
            }).ToList();
    }

    private static async Task<List<object>> LoadLeavesAsync(AppDbContext context, string search, DateTime? from, DateTime? to, string status)
    {
        var q = context.Leaves.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (from.HasValue) q = q.Where(l => l.EndDate >= from);
        if (to.HasValue) q = q.Where(l => l.StartDate <= to);
        if (status == "active") q = q.Where(l => l.IsApproved);
        if (status == "inactive") q = q.Where(l => !l.IsApproved);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(l => l.Employee!.Name.Contains(search) || (l.Reason != null && l.Reason.Contains(search)));

        return (await q.OrderByDescending(l => l.StartDate).ToListAsync())
            .Select(l => (object)new LeaveRow
            {
                الموظف = l.Employee?.Name ?? "",
                النوع = l.LeaveType.ToString(),
                من = l.StartDate.ToString("dd/MM/yyyy"),
                إلى = l.EndDate.ToString("dd/MM/yyyy"),
                الأيام = l.TotalDays,
                معتمدة = l.IsApproved ? "نعم" : "لا",
                السبب = l.Reason ?? ""
            }).ToList();
    }

    private static async Task<List<object>> LoadAnnualRewardsAsync(AppDbContext context, string search, int year)
    {
        var q = context.AnnualRewardPayouts.AsNoTracking().Include(r => r.Employee)
            .Where(r => r.Year == year);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => r.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(r => r.TotalAmount).ToListAsync())
            .Select(r => (object)new RewardRow
            {
                الموظف = r.Employee?.Name ?? "",
                السنة = r.Year,
                النقاط = r.PointsUsed,
                المبلغ = r.TotalAmount,
                المدفوع = r.PaidAmount,
                المتبقي = Math.Max(0, r.TotalAmount - r.PaidAmount)
            }).ToList();
    }

    private static async Task<List<object>> LoadPointsByTypeAsync(AppDbContext context, string search, int year)
    {
        // SignedPoints is a computed CLR property and cannot be translated to SQL — materialize first.
        var q = context.PointLedgers.AsNoTracking()
            .Include(p => p.Employee)
            .Include(p => p.PointType)
            .Where(p => p.Year == year);

        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(p =>
                (p.Employee != null && p.Employee.Name.Contains(search)) ||
                (p.PointType != null && p.PointType.Name.Contains(search)));
        }

        var ledgers = await q.ToListAsync();
        return ledgers
            .GroupBy(p => new
            {
                p.EmployeeId,
                Name = p.Employee?.Name ?? "-",
                Type = p.PointType?.Name ?? "غير محدد"
            })
            .Select(g => new PointRow
            {
                الموظف = g.Key.Name,
                النوع = g.Key.Type,
                النقاط = g.Sum(x => x.SignedPoints),
                التاريخ = year.ToString()
            })
            .OrderByDescending(x => x.النقاط)
            .Cast<object>()
            .ToList();
    }

    private static async Task<List<object>> LoadPointLedgerAsync(AppDbContext context, string search, int year)
    {
        var q = context.PointLedgers.AsNoTracking().Include(p => p.Employee).Include(p => p.PointType)
            .Where(p => p.Year == year);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(p => p.CreatedAt).Take(1000).ToListAsync())
            .Select(p => (object)new PointRow
            {
                الموظف = p.Employee?.Name ?? "",
                النوع = p.PointType?.Name ?? "",
                النقاط = p.SignedPoints,
                التاريخ = p.CreatedAt.ToString("dd/MM/yyyy")
            }).ToList();
    }

    private static async Task<List<object>> LoadRewardPayoutsAsync(AppDbContext context, string search, int year)
        => await LoadAnnualRewardsAsync(context, search, year);

    #endregion

    #region Row DTOs

    private sealed class EmpRow
    {
        public int الرقم { get; set; }
        public string الاسم { get; set; } = "";
        public string الهاتف { get; set; } = "";
        public decimal الراتب { get; set; }
        public string نوع_الراتب { get; set; } = "";
        public string نشط { get; set; } = "";
    }

    private sealed class PayrollRow
    {
        public string الموظف { get; set; } = "";
        public string من { get; set; } = "";
        public string إلى { get; set; } = "";
        public decimal الأساسي { get; set; }
        public decimal خصم_التأخير { get; set; }
        public decimal إضافي { get; set; }
        public decimal أقساط { get; set; }
        public decimal الصافي { get; set; }
        public decimal المدفوع { get; set; }
    }

    private sealed class AttRow
    {
        public string التاريخ { get; set; } = "";
        public string الموظف { get; set; } = "";
        public string الحضور { get; set; } = "";
        public string الانصراف { get; set; } = "";
        public string غائب { get; set; } = "";
        public int دقائق_التأخير { get; set; }
        public decimal ساعات_إضافية { get; set; }
        public decimal خصم_التأخير { get; set; }
        public decimal مكافأة_إضافي { get; set; }
    }

    private sealed class LoanRow
    {
        public string الموظف { get; set; } = "";
        public decimal المبلغ { get; set; }
        public decimal المسدد { get; set; }
        public decimal المتبقي { get; set; }
        public string النوع { get; set; } = "";
        public string التاريخ { get; set; } = "";
        public string مسدد { get; set; } = "";
    }

    private sealed class InstallmentRow
    {
        public string الموظف { get; set; } = "";
        public string الاستحقاق { get; set; } = "";
        public decimal المستحق { get; set; }
        public decimal المدفوع { get; set; }
        public decimal المتبقي { get; set; }
    }

    private sealed class LeaveRow
    {
        public string الموظف { get; set; } = "";
        public string النوع { get; set; } = "";
        public string من { get; set; } = "";
        public string إلى { get; set; } = "";
        public int الأيام { get; set; }
        public string معتمدة { get; set; } = "";
        public string السبب { get; set; } = "";
    }

    private sealed class RewardRow
    {
        public string الموظف { get; set; } = "";
        public int السنة { get; set; }
        public decimal النقاط { get; set; }
        public decimal المبلغ { get; set; }
        public decimal المدفوع { get; set; }
        public decimal المتبقي { get; set; }
    }

    private sealed class PointRow
    {
        public string الموظف { get; set; } = "";
        public string النوع { get; set; } = "";
        public decimal النقاط { get; set; }
        public string التاريخ { get; set; } = "";
    }

    #endregion
}
