using System.Globalization;
using ClosedXML.Excel;
using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>
/// Port of the 15 report loaders in WPF ReportsView.xaml.cs (queries, limits, row shapes and stat cards unchanged)
/// plus the Excel export (ClosedXML).
/// </summary>
public class ReportService : IReportService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly IReadOnlyList<ReportDefinitionDto> Definitions = new List<ReportDefinitionDto>
    {
        new() { Key = "employees_all", Title = "جميع الموظفين", Group = "الموظفون" },
        new() { Key = "employees_salaries", Title = "الرواتب الأساسية", Group = "الموظفون" },
        new() { Key = "employees_payroll", Title = "توزيع الرواتب", Group = "الموظفون" },
        new() { Key = "att_full", Title = "الحضور الكامل", Group = "الحضور" },
        new() { Key = "att_absent", Title = "الغيابات", Group = "الحضور" },
        new() { Key = "att_overtime", Title = "تأخير وإضافي", Group = "الحضور" },
        new() { Key = "att_late", Title = "خصومات التأخير", Group = "الحضور" },
        new() { Key = "loans_all", Title = "جميع القروض", Group = "القروض" },
        new() { Key = "loans_unpaid", Title = "غير المسددة", Group = "القروض" },
        new() { Key = "loans_overdue", Title = "أقساط متأخرة", Group = "القروض" },
        new() { Key = "leaves_all", Title = "جميع الإجازات", Group = "الإجازات" },
        new() { Key = "rewards_annual", Title = "المكافآت السنوية", Group = "النقاط والمكافآت" },
        new() { Key = "rewards_by_type", Title = "النقاط حسب النوع", Group = "النقاط والمكافآت" },
        new() { Key = "rewards_ledger", Title = "سجل النقاط", Group = "النقاط والمكافآت" },
        new() { Key = "rewards_payouts", Title = "صرف المكافآت", Group = "النقاط والمكافآت" }
    };

    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public ReportService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public IReadOnlyList<ReportDefinitionDto> GetDefinitions() => Definitions;

    // ---------------------------------------------------------------- public API

    public async Task<ReportResultDto> GetReportAsync(string key, ReportQuery query, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ViewReports, cancellationToken);
        var (def, data) = await LoadAsync(key, query, cancellationToken);
        return ToResult(def, data);
    }

    public async Task<ReportExportFileDto> ExportAsync(string key, ReportQuery query, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ExportReports, cancellationToken);
        var (def, data) = await LoadAsync(key, query, cancellationToken);

        if (data.Rows.Count == 0)
            throw new ValidationException("لا توجد بيانات للتصدير");

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("التقرير");
        WriteObjectsToSheet(sheet, data);
        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        await _audit.LogAsync("ExportReport", "Report", null, def.Key);

        return new ReportExportFileDto
        {
            Content = stream.ToArray(),
            FileName = $"تقرير_{def.Key}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
    }

    // ---------------------------------------------------------------- dispatch

    private sealed class ReportData
    {
        public Type RowType { get; init; } = typeof(object);
        public List<object> Rows { get; init; } = new();
    }

    private static ReportData Pack<T>(IEnumerable<T> rows) where T : notnull =>
        new() { RowType = typeof(T), Rows = rows.Cast<object>().ToList() };

    private async Task<(ReportDefinitionDto def, ReportData data)> LoadAsync(string key, ReportQuery q, CancellationToken ct)
    {
        var def = Definitions.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase))
                  ?? throw new ValidationException("نوع التقرير غير معروف");

        var search = q.Search?.Trim() ?? string.Empty;
        var from = q.From?.Date;
        var to = q.To?.Date;
        var year = q.Year ?? DateTime.Today.Year;
        var status = string.IsNullOrWhiteSpace(q.Status) ? "all" : q.Status.Trim();

        var data = def.Key switch
        {
            "employees_all" => Pack(await LoadEmployeesAsync(search, status, ct)),
            "employees_salaries" => Pack(await LoadEmployeesAsync(search, status == "all" ? "active" : status, ct)),
            "employees_payroll" => Pack(await LoadPayrollAsync(search, from, to, ct)),
            "att_full" => Pack(await LoadAttendanceAsync(search, from, to, absentOnly: false, ct)),
            "att_absent" => Pack(await LoadAttendanceAsync(search, from, to, absentOnly: true, ct)),
            "att_overtime" => Pack(await LoadOvertimeAsync(search, from, to, ct)),
            "att_late" => Pack(await LoadLateDeductionsAsync(search, from, to, ct)),
            "loans_all" => Pack(await LoadLoansAsync(search, unpaidOnly: false, ct)),
            "loans_unpaid" => Pack(await LoadLoansAsync(search, unpaidOnly: true, ct)),
            "loans_overdue" => Pack(await LoadOverdueInstallmentsAsync(search, ct)),
            "leaves_all" => Pack(await LoadLeavesAsync(search, from, to, status, ct)),
            "rewards_annual" => Pack(await LoadAnnualRewardsAsync(search, year, ct)),
            "rewards_by_type" => Pack(await LoadPointsByTypeAsync(search, year, ct)),
            "rewards_ledger" => Pack(await LoadPointLedgerAsync(search, year, ct)),
            "rewards_payouts" => Pack(await LoadAnnualRewardsAsync(search, year, ct)),
            _ => new ReportData()
        };

        return (def, data);
    }

    // ---------------------------------------------------------------- result / excel mapping

    private static string Header(System.Reflection.PropertyInfo p) => p.Name.Replace('_', ' ');

    private static ReportResultDto ToResult(ReportDefinitionDto def, ReportData data)
    {
        var props = data.RowType.GetProperties();
        var result = new ReportResultDto
        {
            Key = def.Key,
            Title = def.Title,
            Columns = props.Select(Header).ToList(),
            RowCount = data.Rows.Count,
            Stats = BuildStats(def.Key, data)
        };

        foreach (var row in data.Rows)
        {
            var dict = new Dictionary<string, object?>();
            foreach (var p in props)
                dict[Header(p)] = p.GetValue(row);
            result.Rows.Add(dict);
        }

        return result;
    }

    private static void WriteObjectsToSheet(IXLWorksheet sheet, ReportData data)
    {
        var props = data.RowType.GetProperties();
        for (var c = 0; c < props.Length; c++)
            sheet.Cell(1, c + 1).Value = Header(props[c]);

        for (var r = 0; r < data.Rows.Count; r++)
        {
            var item = data.Rows[r];
            for (var c = 0; c < props.Length; c++)
            {
                var cell = sheet.Cell(r + 2, c + 1);
                switch (props[c].GetValue(item))
                {
                    case decimal d: cell.Value = d; break;
                    case int i: cell.Value = i; break;
                    case null: cell.Value = string.Empty; break;
                    case var v: cell.Value = v.ToString() ?? string.Empty; break;
                }
            }
        }
    }

    // ---------------------------------------------------------------- stats (WPF ReportsView.UpdateStats)

    private static List<ReportStatDto> BuildStats(string key, ReportData data)
    {
        var stats = new List<ReportStatDto> { new() { Label = "عدد السجلات", Value = data.Rows.Count } };
        void Add(string label, decimal value) => stats.Add(new ReportStatDto { Label = label, Value = value });

        switch (key)
        {
            case "employees_all":
            case "employees_salaries":
            {
                var rows = data.Rows.OfType<EmpRow>().ToList();
                Add("نشطون", rows.Count(r => r.نشط == "نعم"));
                Add("إجمالي الرواتب", rows.Sum(r => r.الراتب));
                Add("متوسط الراتب", rows.Count == 0 ? 0 : rows.Average(r => r.الراتب));
                break;
            }
            case "employees_payroll":
            {
                var rows = data.Rows.OfType<PayrollRow>().ToList();
                Add("صافي موزع", rows.Sum(r => r.الصافي));
                Add("مدفوع", rows.Sum(r => r.المدفوع));
                Add("خصم تأخير", rows.Sum(r => r.خصم_التأخير));
                break;
            }
            case "att_full":
            case "att_absent":
            {
                var rows = data.Rows.OfType<AttRow>().ToList();
                Add("حضور", rows.Count(r => r.غائب == "لا"));
                Add("غياب", rows.Count(r => r.غائب == "نعم"));
                Add("دقائق تأخير", rows.Sum(r => r.دقائق_التأخير));
                break;
            }
            case "att_overtime":
            case "att_late":
            {
                var rows = data.Rows.OfType<AttRow>().ToList();
                Add("ساعات إضافية", rows.Sum(r => r.ساعات_إضافية));
                Add("مكافأة إضافي", rows.Sum(r => r.مكافأة_إضافي));
                Add("خصم تأخير", rows.Sum(r => r.خصم_التأخير));
                break;
            }
            case "loans_all":
            case "loans_unpaid":
            {
                var rows = data.Rows.OfType<LoanRow>().ToList();
                Add("إجمالي القروض", rows.Sum(r => r.المبلغ));
                Add("مسدد", rows.Sum(r => r.المسدد));
                Add("متبقي", rows.Sum(r => r.المتبقي));
                break;
            }
            case "loans_overdue":
            {
                var rows = data.Rows.OfType<InstallmentRow>().ToList();
                Add("مستحق", rows.Sum(r => r.المستحق));
                Add("مدفوع", rows.Sum(r => r.المدفوع));
                Add("متبقي", rows.Sum(r => r.المتبقي));
                break;
            }
            case "leaves_all":
            {
                var rows = data.Rows.OfType<LeaveRow>().ToList();
                Add("معتمدة", rows.Count(r => r.معتمدة == "نعم"));
                Add("أيام", rows.Sum(r => r.الأيام));
                Add("غير معتمدة", rows.Count(r => r.معتمدة == "لا"));
                break;
            }
            default:
            {
                if (data.RowType == typeof(RewardRow))
                {
                    var rows = data.Rows.OfType<RewardRow>().ToList();
                    Add("إجمالي المكافأة", rows.Sum(r => r.المبلغ));
                    Add("مدفوع", rows.Sum(r => r.المدفوع));
                    Add("متبقي", rows.Sum(r => r.المتبقي));
                }
                else if (data.RowType == typeof(PointRow))
                {
                    var rows = data.Rows.OfType<PointRow>().ToList();
                    Add("إجمالي النقاط", rows.Sum(r => r.النقاط));
                    Add("إضافة", rows.Where(r => r.النقاط > 0).Sum(r => r.النقاط));
                    Add("خصم", rows.Where(r => r.النقاط < 0).Sum(r => r.النقاط));
                }
                break;
            }
        }

        return stats;
    }

    // ---------------------------------------------------------------- loaders (WPF ReportsView #region Loaders)

    private async Task<List<EmpRow>> LoadEmployeesAsync(string search, string status, CancellationToken ct)
    {
        var q = _context.Employees.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => e.Name.Contains(search) || (e.PhoneNumber != null && e.PhoneNumber.Contains(search)));
        if (status == "active") q = q.Where(e => e.IsActive);
        if (status == "inactive") q = q.Where(e => !e.IsActive);

        return (await q.OrderBy(e => e.Name).ToListAsync(ct))
            .Select(e => new EmpRow
            {
                الرقم = e.EmployeeId,
                الاسم = e.Name,
                الهاتف = e.PhoneNumber ?? "",
                الراتب = e.Salary,
                نوع_الراتب = e.SalaryType == SalaryType.Monthly ? "شهري" : "أسبوعي",
                نشط = e.IsActive ? "نعم" : "لا"
            }).ToList();
    }

    private async Task<List<PayrollRow>> LoadPayrollAsync(string search, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var q = _context.PayrollItems.AsNoTracking().Include(i => i.Employee).Include(i => i.PayrollRun).AsQueryable();
        if (from.HasValue) q = q.Where(i => i.PayrollRun!.PeriodEnd >= from);
        if (to.HasValue) q = q.Where(i => i.PayrollRun!.PeriodStart <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(i => i.PayrollItemId).Take(500).ToListAsync(ct))
            .Select(i => new PayrollRow
            {
                الموظف = i.Employee?.Name ?? "",
                من = i.PayrollRun?.PeriodStart.ToString("dd/MM/yyyy", Inv) ?? "",
                إلى = i.PayrollRun?.PeriodEnd.ToString("dd/MM/yyyy", Inv) ?? "",
                الأساسي = i.BaseSalary,
                خصم_التأخير = i.LateDeductions,
                إضافي = i.OvertimeBonuses,
                أقساط = i.LoanDeductions,
                الصافي = i.NetSalary,
                المدفوع = i.PaidAmount
            }).ToList();
    }

    private async Task<List<AttRow>> LoadAttendanceAsync(string search, DateTime? from, DateTime? to, bool absentOnly, CancellationToken ct)
    {
        var q = _context.Attendances.AsNoTracking().Include(a => a.Employee).AsQueryable();
        if (absentOnly) q = q.Where(a => a.IsAbsent);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync(ct))
            .Select(ToAttRow).ToList();
    }

    private async Task<List<AttRow>> LoadOvertimeAsync(string search, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var q = _context.Attendances.AsNoTracking().Include(a => a.Employee)
            .Where(a => a.ExtraHours > 0 || a.LateMinutes > 0);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync(ct))
            .Select(ToAttRow).ToList();
    }

    private async Task<List<AttRow>> LoadLateDeductionsAsync(string search, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var q = _context.Attendances.AsNoTracking().Include(a => a.Employee)
            .Where(a => a.LateDeductionValue > 0);
        if (from.HasValue) q = q.Where(a => a.Date >= from);
        if (to.HasValue) q = q.Where(a => a.Date <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(a => a.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(a => a.Date).Take(1000).ToListAsync(ct))
            .Select(ToAttRow).ToList();
    }

    private static AttRow ToAttRow(Attendance a) => new()
    {
        التاريخ = a.Date.ToString("dd/MM/yyyy", Inv),
        الموظف = a.Employee?.Name ?? "",
        الحضور = a.CheckInTime?.ToString("HH:mm", Inv) ?? "",
        الانصراف = a.CheckOutTime?.ToString("HH:mm", Inv) ?? "",
        غائب = a.IsAbsent ? "نعم" : "لا",
        دقائق_التأخير = a.LateMinutes,
        ساعات_إضافية = a.ExtraHours,
        خصم_التأخير = a.LateDeductionValue,
        مكافأة_إضافي = a.OvertimeBonusValue
    };

    private async Task<List<LoanRow>> LoadLoansAsync(string search, bool unpaidOnly, CancellationToken ct)
    {
        var q = _context.Loans.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (unpaidOnly) q = q.Where(l => !l.IsFullyPaid);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(l => l.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(l => l.LoanDate).ToListAsync(ct))
            .Select(l => new LoanRow
            {
                الموظف = l.Employee?.Name ?? "",
                المبلغ = l.Amount,
                المسدد = l.PaidAmount,
                المتبقي = l.Amount - l.PaidAmount,
                النوع = l.LoanType == LoanType.Monthly ? "شهري" : "أسبوعي",
                التاريخ = l.LoanDate.ToString("dd/MM/yyyy", Inv),
                مسدد = l.IsFullyPaid ? "نعم" : "لا"
            }).ToList();
    }

    private async Task<List<InstallmentRow>> LoadOverdueInstallmentsAsync(string search, CancellationToken ct)
    {
        var today = DateTime.Today;
        var q = _context.LoanInstallments.AsNoTracking()
            .Include(i => i.Loan)!.ThenInclude(l => l!.Employee)
            .Where(i => i.AmountPaid < i.AmountDue && i.DueDate < today);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Loan!.Employee!.Name.Contains(search));

        return (await q.OrderBy(i => i.DueDate).ToListAsync(ct))
            .Select(i => new InstallmentRow
            {
                الموظف = i.Loan?.Employee?.Name ?? "",
                الاستحقاق = i.DueDate.ToString("dd/MM/yyyy", Inv),
                المستحق = i.AmountDue,
                المدفوع = i.AmountPaid,
                المتبقي = i.AmountDue - i.AmountPaid
            }).ToList();
    }

    private async Task<List<LeaveRow>> LoadLeavesAsync(string search, DateTime? from, DateTime? to, string status, CancellationToken ct)
    {
        var q = _context.Leaves.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (from.HasValue) q = q.Where(l => l.EndDate >= from);
        if (to.HasValue) q = q.Where(l => l.StartDate <= to);
        if (status == "active") q = q.Where(l => l.IsApproved);
        if (status == "inactive") q = q.Where(l => !l.IsApproved);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(l => l.Employee!.Name.Contains(search) || (l.Reason != null && l.Reason.Contains(search)));

        return (await q.OrderByDescending(l => l.StartDate).ToListAsync(ct))
            .Select(l => new LeaveRow
            {
                الموظف = l.Employee?.Name ?? "",
                النوع = l.LeaveType.ToString(),
                من = l.StartDate.ToString("dd/MM/yyyy", Inv),
                إلى = l.EndDate.ToString("dd/MM/yyyy", Inv),
                الأيام = l.TotalDays,
                معتمدة = l.IsApproved ? "نعم" : "لا",
                السبب = l.Reason ?? ""
            }).ToList();
    }

    private async Task<List<RewardRow>> LoadAnnualRewardsAsync(string search, int year, CancellationToken ct)
    {
        var q = _context.AnnualRewardPayouts.AsNoTracking().Include(r => r.Employee)
            .Where(r => r.Year == year);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => r.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(r => r.TotalAmount).ToListAsync(ct))
            .Select(r => new RewardRow
            {
                الموظف = r.Employee?.Name ?? "",
                السنة = r.Year,
                النقاط = r.PointsUsed,
                المبلغ = r.TotalAmount,
                المدفوع = r.PaidAmount,
                المتبقي = Math.Max(0, r.TotalAmount - r.PaidAmount)
            }).ToList();
    }

    private async Task<List<PointRow>> LoadPointsByTypeAsync(string search, int year, CancellationToken ct)
    {
        // SignedPoints is a computed CLR property and cannot be translated to SQL — materialize first.
        var q = _context.PointLedgers.AsNoTracking()
            .Include(p => p.Employee)
            .Include(p => p.PointType)
            .Where(p => p.Year == year);

        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(p =>
                (p.Employee != null && p.Employee.Name.Contains(search)) ||
                (p.PointType != null && p.PointType.Name.Contains(search)));
        }

        var ledgers = await q.ToListAsync(ct);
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
                التاريخ = year.ToString(Inv)
            })
            .OrderByDescending(x => x.النقاط)
            .ToList();
    }

    private async Task<List<PointRow>> LoadPointLedgerAsync(string search, int year, CancellationToken ct)
    {
        var q = _context.PointLedgers.AsNoTracking().Include(p => p.Employee).Include(p => p.PointType)
            .Where(p => p.Year == year);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Employee!.Name.Contains(search));

        return (await q.OrderByDescending(p => p.CreatedAt).Take(1000).ToListAsync(ct))
            .Select(p => new PointRow
            {
                الموظف = p.Employee?.Name ?? "",
                النوع = p.PointType?.Name ?? "",
                النقاط = p.SignedPoints,
                التاريخ = p.CreatedAt.ToString("dd/MM/yyyy", Inv)
            }).ToList();
    }

    // ---------------------------------------------------------------- row shapes (WPF #region Row DTOs)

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
}
