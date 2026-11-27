using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class PayrollPreviewItem
{
    public bool IsSelected { get; set; } = true;
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public decimal LateDeductions { get; set; }
    public decimal OvertimeBonuses { get; set; }
    public decimal LoanDeductions { get; set; }
    public decimal NetSalary { get; set; }
    public List<int> InstallmentIds { get; set; } = new();
}

public class PayrollService
{
    private readonly LoanService _loanService = new();

    public async Task<List<PayrollPreviewItem>> PreviewAsync(PayrollPeriodType periodType, DateTime periodStart, DateTime periodEnd)
    {
        PermissionService.Require(AppPermission.ViewPayroll);
        periodStart = periodStart.Date;
        periodEnd = periodEnd.Date;

        using var context = new AppDbContext();
        var salaryType = periodType == PayrollPeriodType.Weekly ? SalaryType.Weekly : SalaryType.Monthly;
        var loanType = periodType == PayrollPeriodType.Weekly ? LoanType.Weekly : LoanType.Monthly;

        var employees = await context.Employees
            .Where(e => e.IsActive && e.SalaryType == salaryType)
            .OrderBy(e => e.Name)
            .ToListAsync();

        var result = new List<PayrollPreviewItem>();
        foreach (var emp in employees)
        {
            var attendances = await context.Attendances
                .Where(a => a.EmployeeId == emp.EmployeeId && a.Date >= periodStart && a.Date <= periodEnd)
                .ToListAsync();

            var present = attendances.Count(a => !a.IsAbsent);
            var absent = attendances.Count(a => a.IsAbsent);
            var late = attendances.Sum(a => a.LateDeductionValue);
            var ot = attendances.Sum(a => a.OvertimeBonusValue);

            var installments = await _loanService.GetDueInstallmentsForPayrollAsync(context, emp.EmployeeId, loanType, periodStart, periodEnd);
            var gross = emp.Salary + ot - late;
            decimal loanDeduction = 0;
            var installmentIds = new List<int>();
            var available = Math.Max(0, gross);

            foreach (var inst in installments)
            {
                var remaining = inst.AmountDue - inst.AmountPaid;
                if (remaining <= 0 || available <= 0) continue;
                var take = Math.Min(remaining, available);
                loanDeduction += take;
                available -= take;
                installmentIds.Add(inst.InstallmentId);
            }

            var net = Math.Round(gross - loanDeduction, 2);
            result.Add(new PayrollPreviewItem
            {
                EmployeeId = emp.EmployeeId,
                EmployeeName = emp.Name,
                BaseSalary = emp.Salary,
                PresentDays = present,
                AbsentDays = absent,
                LateDeductions = late,
                OvertimeBonuses = ot,
                LoanDeductions = loanDeduction,
                NetSalary = Math.Max(0, net),
                InstallmentIds = installmentIds
            });
        }

        return result;
    }

    public async Task<PayrollRun> DistributeAsync(
        PayrollPeriodType periodType,
        DateTime periodStart,
        DateTime periodEnd,
        IEnumerable<int>? selectedEmployeeIds = null,
        string? notes = null)
    {
        PermissionService.Require(AppPermission.DistributePayroll);
        periodStart = periodStart.Date;
        periodEnd = periodEnd.Date;

        using var context = new AppDbContext();
        var exists = await context.PayrollRuns.AnyAsync(r =>
            r.PeriodType == periodType && r.PeriodStart == periodStart && r.PeriodEnd == periodEnd);
        if (exists)
            throw new InvalidOperationException("تم توزيع راتب هذه الفترة مسبقاً");

        var preview = await PreviewAsync(periodType, periodStart, periodEnd);
        if (selectedEmployeeIds != null)
        {
            var selected = selectedEmployeeIds.ToHashSet();
            preview = preview.Where(p => selected.Contains(p.EmployeeId)).ToList();
        }

        if (preview.Count == 0)
            throw new InvalidOperationException("لم يتم اختيار أي موظف للتوزيع");

        using var tx = await context.Database.BeginTransactionAsync();

        try
        {
            var run = new PayrollRun
            {
                PeriodType = periodType,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                CreatedAt = DateTime.Now,
                CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
                Status = PayrollRunStatus.Distributed,
                Notes = notes
            };
            context.PayrollRuns.Add(run);
            await context.SaveChangesAsync();

            var loanType = periodType == PayrollPeriodType.Weekly ? LoanType.Weekly : LoanType.Monthly;

            foreach (var p in preview)
            {
                var item = new PayrollItem
                {
                    PayrollRunId = run.PayrollRunId,
                    EmployeeId = p.EmployeeId,
                    BaseSalary = p.BaseSalary,
                    PresentDays = p.PresentDays,
                    AbsentDays = p.AbsentDays,
                    LateDeductions = p.LateDeductions,
                    OvertimeBonuses = p.OvertimeBonuses,
                    LoanDeductions = p.LoanDeductions,
                    NetSalary = p.NetSalary,
                    PaidAmount = 0
                };
                context.PayrollItems.Add(item);
                await context.SaveChangesAsync();

                // Apply installment deductions with partial support
                var installments = await _loanService.GetDueInstallmentsForPayrollAsync(context, p.EmployeeId, loanType, periodStart, periodEnd);
                var available = Math.Max(0, p.BaseSalary + p.OvertimeBonuses - p.LateDeductions);

                foreach (var inst in installments)
                {
                    var remaining = inst.AmountDue - inst.AmountPaid;
                    if (remaining <= 0 || available <= 0) break;
                    var take = Math.Min(remaining, available);
                    await _loanService.PayInstallmentAsync(inst.InstallmentId, take, DateTime.Now,
                        $"اقتطاع من راتب الفترة {periodStart:yyyy-MM-dd} → {periodEnd:yyyy-MM-dd}",
                        LoanPaymentSource.Payroll, item.PayrollItemId, context);
                    available -= take;
                }
            }

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            await AuditService.LogAsync("DistributePayroll", "PayrollRun", run.PayrollRunId,
                $"{periodType} {periodStart:yyyy-MM-dd}/{periodEnd:yyyy-MM-dd}");
            return run;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<SalaryPayment> PaySalaryAsync(int payrollItemId, decimal amount, DateTime paymentDate, string? notes)
    {
        PermissionService.Require(AppPermission.PaySalary);
        if (amount <= 0) throw new InvalidOperationException("المبلغ غير صالح");

        using var context = new AppDbContext();
        using var tx = await context.Database.BeginTransactionAsync();

        try
        {
            var item = await context.PayrollItems
                .Include(i => i.PayrollRun)
                .FirstAsync(i => i.PayrollItemId == payrollItemId);

            var remaining = item.NetSalary - item.PaidAmount;
            if (amount > remaining)
                throw new InvalidOperationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

            var payment = new SalaryPayment
            {
                PayrollItemId = payrollItemId,
                Amount = amount,
                PaymentDate = paymentDate,
                CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
                Notes = notes
            };
            context.SalaryPayments.Add(payment);
            item.PaidAmount += amount;

            var run = item.PayrollRun!;
            var items = await context.PayrollItems.Where(i => i.PayrollRunId == run.PayrollRunId).ToListAsync();
            // refresh current item in list
            foreach (var i in items.Where(i => i.PayrollItemId == item.PayrollItemId))
                i.PaidAmount = item.PaidAmount;

            if (items.All(i => i.PaidAmount >= i.NetSalary))
                run.Status = PayrollRunStatus.FullyPaid;
            else if (items.Any(i => i.PaidAmount > 0))
                run.Status = PayrollRunStatus.PartiallyPaid;

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            await AuditService.LogAsync("PaySalary", "SalaryPayment", payment.SalaryPaymentId, $"مبلغ {amount}");
            return payment;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
