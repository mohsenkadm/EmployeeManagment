using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF PayrollService + PayrollView logic. Calculation rules are unchanged.</summary>
public class PayrollService : IPayrollService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly LoanService _loanService;
    private readonly IAttendanceRecalculationService _attendanceRecalculation;

    public PayrollService(
        AppDbContext context,
        ICurrentUserService currentUser,
        IAuditService audit,
        LoanService loanService,
        IAttendanceRecalculationService attendanceRecalculation)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
        _loanService = loanService;
        _attendanceRecalculation = attendanceRecalculation;
    }

    // ---------------------------------------------------------------- preview

    public async Task<PayrollPreviewResultDto> PreviewAsync(PayrollPeriodType periodType, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ViewPayroll, cancellationToken);
        ValidatePeriod(periodStart, periodEnd);

        var items = await BuildPreviewAsync(periodType, periodStart.Date, periodEnd.Date, cancellationToken);
        return new PayrollPreviewResultDto
        {
            PeriodType = periodType,
            PeriodStart = periodStart.Date,
            PeriodEnd = periodEnd.Date,
            Items = items,
            TotalNetSalary = items.Sum(i => i.NetSalary)
        };
    }

    private async Task<List<PayrollPreviewItemDto>> BuildPreviewAsync(PayrollPeriodType periodType, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken)
    {
        // Always recompute late/overtime from current settings before payroll math
        await _attendanceRecalculation.RecalculateAsync(periodStart, periodEnd, cancellationToken);

        var salaryType = periodType == PayrollPeriodType.Weekly ? SalaryType.Weekly : SalaryType.Monthly;
        var loanType = periodType == PayrollPeriodType.Weekly ? LoanType.Weekly : LoanType.Monthly;

        var employees = await _context.Employees.AsNoTracking()
            .Where(e => e.IsActive && e.SalaryType == salaryType)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);

        var result = new List<PayrollPreviewItemDto>();
        foreach (var emp in employees)
        {
            var attendances = await _context.Attendances.AsNoTracking()
                .Where(a => a.EmployeeId == emp.EmployeeId && a.Date >= periodStart && a.Date <= periodEnd)
                .ToListAsync(cancellationToken);

            var present = attendances.Count(a => !a.IsAbsent);
            var absent = attendances.Count(a => a.IsAbsent);
            var late = attendances.Sum(a => a.LateDeductionValue);
            var ot = attendances.Sum(a => a.OvertimeBonusValue);

            var installments = await _loanService.GetDueInstallmentsForPayrollAsync(emp.EmployeeId, loanType, periodStart, periodEnd, track: false, cancellationToken);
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
            result.Add(new PayrollPreviewItemDto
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

    // ---------------------------------------------------------------- distribute

    public async Task<PayrollRunDto> DistributeAsync(DistributePayrollRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.DistributePayroll, cancellationToken);
        ValidatePeriod(request.PeriodStart, request.PeriodEnd);

        var periodType = request.PeriodType;
        var periodStart = request.PeriodStart.Date;
        var periodEnd = request.PeriodEnd.Date;

        var exists = await _context.PayrollRuns.AnyAsync(r =>
            r.PeriodType == periodType && r.PeriodStart == periodStart && r.PeriodEnd == periodEnd, cancellationToken);
        if (exists)
            throw new ValidationException("تم توزيع راتب هذه الفترة مسبقاً");

        var preview = await BuildPreviewAsync(periodType, periodStart, periodEnd, cancellationToken);
        if (request.SelectedEmployeeIds != null)
        {
            var selected = request.SelectedEmployeeIds.ToHashSet();
            preview = preview.Where(p => selected.Contains(p.EmployeeId)).ToList();
        }

        if (preview.Count == 0)
            throw new ValidationException("لم يتم اختيار أي موظف للتوزيع");

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var run = new PayrollRun
            {
                PeriodType = periodType,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                CreatedAt = DateTime.Now,
                CreatedByAdminId = _currentUser.AdminId,
                Status = PayrollRunStatus.Distributed,
                Notes = request.Notes
            };
            _context.PayrollRuns.Add(run);
            await _context.SaveChangesAsync(cancellationToken);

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
                _context.PayrollItems.Add(item);
                await _context.SaveChangesAsync(cancellationToken);

                // Apply installment deductions with partial support
                var installments = await _loanService.GetDueInstallmentsForPayrollAsync(p.EmployeeId, loanType, periodStart, periodEnd, track: true, cancellationToken);
                var available = Math.Max(0, p.BaseSalary + p.OvertimeBonuses - p.LateDeductions);

                foreach (var inst in installments)
                {
                    var remaining = inst.AmountDue - inst.AmountPaid;
                    if (remaining <= 0 || available <= 0) break;
                    var take = Math.Min(remaining, available);
                    await _loanService.ApplyPaymentAsync(inst.InstallmentId, take, DateTime.Now,
                        $"اقتطاع من راتب الفترة {periodStart:yyyy-MM-dd} → {periodEnd:yyyy-MM-dd}",
                        LoanPaymentSource.Payroll, item.PayrollItemId, cancellationToken);
                    available -= take;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _audit.LogAsync("DistributePayroll", "PayrollRun", run.PayrollRunId,
                $"{periodType} {periodStart:yyyy-MM-dd}/{periodEnd:yyyy-MM-dd}");

            return new PayrollRunDto
            {
                PayrollRunId = run.PayrollRunId,
                PeriodType = run.PeriodType,
                PeriodStart = run.PeriodStart,
                PeriodEnd = run.PeriodEnd,
                CreatedAt = run.CreatedAt,
                CreatedByAdminId = run.CreatedByAdminId,
                Status = run.Status,
                Notes = run.Notes,
                ItemsCount = preview.Count,
                TotalNetSalary = preview.Sum(p => p.NetSalary),
                TotalPaid = 0,
                TotalRemaining = preview.Sum(p => p.NetSalary)
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // ---------------------------------------------------------------- pay salary

    public async Task<SalaryPaymentDto> PaySalaryAsync(int payrollItemId, PaySalaryRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.PaySalary, cancellationToken);

        if (request.Amount <= 0)
            throw new ValidationException("المبلغ غير صالح");
        var amount = Math.Round(request.Amount, 2);
        var paymentDate = request.PaymentDate ?? DateTime.Today;
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var item = await _context.PayrollItems
                .Include(i => i.PayrollRun)
                .FirstOrDefaultAsync(i => i.PayrollItemId == payrollItemId, cancellationToken)
                ?? throw new KeyNotFoundException("بند الراتب غير موجود");

            var remaining = item.NetSalary - item.PaidAmount;
            if (amount > remaining)
                throw new ValidationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

            var payment = new SalaryPayment
            {
                PayrollItemId = payrollItemId,
                Amount = amount,
                PaymentDate = paymentDate,
                CreatedByAdminId = _currentUser.AdminId,
                Notes = notes
            };
            _context.SalaryPayments.Add(payment);
            item.PaidAmount += amount;

            var run = item.PayrollRun!;
            // Loading the run items returns the already tracked (updated) instance for the current item
            var items = await _context.PayrollItems.Where(i => i.PayrollRunId == run.PayrollRunId).ToListAsync(cancellationToken);

            if (items.All(i => i.PaidAmount >= i.NetSalary))
                run.Status = PayrollRunStatus.FullyPaid;
            else if (items.Any(i => i.PaidAmount > 0))
                run.Status = PayrollRunStatus.PartiallyPaid;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            await _audit.LogAsync("PaySalary", "SalaryPayment", payment.SalaryPaymentId, $"مبلغ {amount}");

            return new SalaryPaymentDto
            {
                SalaryPaymentId = payment.SalaryPaymentId,
                PayrollItemId = payment.PayrollItemId,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                CreatedByAdminId = payment.CreatedByAdminId,
                Notes = payment.Notes,
                ItemPaidAmount = item.PaidAmount,
                ItemRemaining = item.Remaining,
                RunStatus = run.Status
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // ---------------------------------------------------------------- queries

    public async Task<PayrollItemsResultDto> GetItemsAsync(int? runId, int take, CancellationToken cancellationToken = default)
    {
        if (take < 1) take = 200;
        if (take > 1000) take = 1000;

        var query = _context.PayrollItems.AsNoTracking()
            .Include(i => i.Employee)
            .Include(i => i.PayrollRun)
            .AsQueryable();
        if (runId.HasValue) query = query.Where(i => i.PayrollRunId == runId.Value);

        var items = await query
            .OrderByDescending(i => i.PayrollItemId)
            .Take(take)
            .ToListAsync(cancellationToken);

        return new PayrollItemsResultDto
        {
            Items = items.Select(ToItemDto).ToList(),
            TotalDistributed = items.Sum(i => i.NetSalary),
            TotalPaid = items.Sum(i => i.PaidAmount),
            TotalRemaining = items.Sum(i => i.Remaining)
        };
    }

    public async Task<List<PayrollRunDto>> GetRunsAsync(CancellationToken cancellationToken = default)
    {
        return await RunProjection(_context.PayrollRuns.AsNoTracking())
            .OrderByDescending(r => r.PayrollRunId)
            .ToListAsync(cancellationToken);
    }

    public async Task<PayrollRunDto?> GetRunByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await RunProjection(_context.PayrollRuns.AsNoTracking().Where(r => r.PayrollRunId == id))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static IQueryable<PayrollRunDto> RunProjection(IQueryable<PayrollRun> runs) =>
        runs.Select(r => new PayrollRunDto
        {
            PayrollRunId = r.PayrollRunId,
            PeriodType = r.PeriodType,
            PeriodStart = r.PeriodStart,
            PeriodEnd = r.PeriodEnd,
            CreatedAt = r.CreatedAt,
            CreatedByAdminId = r.CreatedByAdminId,
            Status = r.Status,
            Notes = r.Notes,
            ItemsCount = r.Items.Count(),
            TotalNetSalary = r.Items.Sum(i => (decimal?)i.NetSalary) ?? 0,
            TotalPaid = r.Items.Sum(i => (decimal?)i.PaidAmount) ?? 0,
            TotalRemaining = (r.Items.Sum(i => (decimal?)i.NetSalary) ?? 0) - (r.Items.Sum(i => (decimal?)i.PaidAmount) ?? 0)
        });

    private static void ValidatePeriod(DateTime start, DateTime end)
    {
        if (start == default || end == default)
            throw new ValidationException("حدد الفترة");
        if (end.Date < start.Date)
            throw new ValidationException("تاريخ نهاية الفترة يجب أن يكون بعد تاريخ البداية");
    }

    private static PayrollItemDto ToItemDto(PayrollItem i) => new()
    {
        PayrollItemId = i.PayrollItemId,
        PayrollRunId = i.PayrollRunId,
        PeriodType = i.PayrollRun?.PeriodType ?? PayrollPeriodType.Weekly,
        PeriodStart = i.PayrollRun?.PeriodStart ?? default,
        PeriodEnd = i.PayrollRun?.PeriodEnd ?? default,
        EmployeeId = i.EmployeeId,
        EmployeeName = i.Employee?.Name ?? $"موظف #{i.EmployeeId}",
        BaseSalary = i.BaseSalary,
        PresentDays = i.PresentDays,
        AbsentDays = i.AbsentDays,
        LateDeductions = i.LateDeductions,
        OvertimeBonuses = i.OvertimeBonuses,
        LoanDeductions = i.LoanDeductions,
        OtherDeductions = i.OtherDeductions,
        OtherAdditions = i.OtherAdditions,
        NetSalary = i.NetSalary,
        PaidAmount = i.PaidAmount,
        Remaining = i.Remaining
    };
}
