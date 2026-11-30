using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>
/// Port of WPF LoanService + LoansView/LoanDialog logic.
/// The payroll-facing helpers (<see cref="ApplyPaymentAsync"/>, <see cref="GetDueInstallmentsForPayrollAsync"/>)
/// work on the shared scoped context so PayrollService can run them inside its own transaction.
/// </summary>
public class LoanService : ILoanService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public LoanService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    // ---------------------------------------------------------------- queries

    public async Task<LoanListResultDto> GetLoansAsync(string? search, string? type, CancellationToken cancellationToken = default)
    {
        var query = _context.Loans.AsNoTracking().AsQueryable();

        search = search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(l => l.Employee!.Name.Contains(search));

        if (type == "Weekly") query = query.Where(l => l.LoanType == LoanType.Weekly);
        if (type == "Monthly") query = query.Where(l => l.LoanType == LoanType.Monthly || l.LoanType == LoanType.Installment);

        var loans = await query
            .Include(l => l.Employee)
            .OrderByDescending(l => l.LoanDate)
            .ThenByDescending(l => l.LoanId)
            .ToListAsync(cancellationToken);

        return new LoanListResultDto
        {
            Items = loans.Select(l => ToDto(l, l.Employee?.Name ?? "-")).ToList(),
            TotalAmount = loans.Sum(l => l.Amount)
        };
    }

    public async Task<LoanDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var loan = await _context.Loans.AsNoTracking()
            .Include(l => l.Employee)
            .Include(l => l.Installments)
            .Include(l => l.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(l => l.LoanId == id, cancellationToken);
        if (loan == null) return null;

        var name = loan.Employee?.Name ?? "-";
        var today = DateTime.Today;
        var detail = new LoanDetailDto();
        CopyLoan(loan, name, detail);
        detail.Installments = loan.Installments
            .OrderBy(i => i.SequenceNumber)
            .Select(i =>
            {
                var dto = ToInstallmentDto(i, loan.EmployeeId, name);
                if (i.AmountPaid < i.AmountDue && i.DueDate.Date < today && i.Status != InstallmentStatus.Overdue)
                    dto.Status = InstallmentStatus.Overdue;
                return dto;
            })
            .ToList();
        detail.Payments = loan.Payments
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.LoanPaymentId)
            .Select(ToPaymentDto)
            .ToList();
        return detail;
    }

    public async Task<InstallmentPageDto> GetInstallmentsAsync(InstallmentQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 25 : query.PageSize;

        var q = _context.LoanInstallments.AsNoTracking().AsQueryable();

        var search = query.Search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Loan!.Employee!.Name.Contains(search));
        if (query.Type == "Weekly")
            q = q.Where(i => i.Loan!.LoanType == LoanType.Weekly);
        if (query.Type == "Monthly")
            q = q.Where(i => i.Loan!.LoanType == LoanType.Monthly || i.Loan!.LoanType == LoanType.Installment);

        var status = query.Status;
        if (status != null && status != "all" && Enum.TryParse<InstallmentStatus>(status, out var st))
            q = q.Where(i => i.Status == st);

        var all = await q
            .Select(i => new InstallmentDto
            {
                InstallmentId = i.InstallmentId,
                LoanId = i.LoanId,
                EmployeeId = i.Loan!.EmployeeId,
                EmployeeName = i.Loan!.Employee!.Name,
                SequenceNumber = i.SequenceNumber,
                DueDate = i.DueDate,
                AmountDue = i.AmountDue,
                AmountPaid = i.AmountPaid,
                Status = i.Status
            })
            .ToListAsync(cancellationToken);

        // Refresh overdue statuses in memory for display (WPF LoansView.LoadAsync)
        var today = DateTime.Today;
        foreach (var i in all)
        {
            i.Remaining = Math.Max(0, i.AmountDue - i.AmountPaid);
            if (i.AmountPaid < i.AmountDue && i.DueDate.Date < today && i.Status != InstallmentStatus.Overdue)
                i.Status = InstallmentStatus.Overdue;
        }

        var items = all
            .OrderBy(i => i.DueDate)
            .ThenBy(i => i.InstallmentId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new InstallmentPageDto
        {
            Items = items,
            TotalCount = all.Count,
            Page = page,
            PageSize = pageSize,
            DueCount = all.Count(i => i.Status is InstallmentStatus.Due or InstallmentStatus.PartiallyPaid),
            OverdueCount = all.Count(i => i.Status == InstallmentStatus.Overdue || (i.AmountPaid < i.AmountDue && i.DueDate.Date < today)),
            RemainingAmount = all.Sum(i => i.Remaining)
        };
    }

    // ---------------------------------------------------------------- create / update / delete

    public async Task<LoanDto> CreateLoanAsync(CreateLoanRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.AddLoan, cancellationToken);

        // LoanDialog.SaveButton_Click validation
        if (request.EmployeeId <= 0)
            throw new ValidationException("اختر الموظف");
        if (request.Amount <= 0)
            throw new ValidationException("مبلغ غير صالح");
        if (request.InstallmentCount <= 0)
            throw new ValidationException("عدد أقساط غير صالح");
        if (request.Notes != null && request.Notes.Trim().Length > 200)
            throw new ValidationException("الملاحظات يجب ألا تتجاوز 200 حرف");

        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == request.EmployeeId, cancellationToken)
            ?? throw new ValidationException("الموظف غير موجود");

        // WPF dialog: anything other than Monthly is saved as Weekly
        var type = request.LoanType == LoanType.Monthly ? LoanType.Monthly : LoanType.Weekly;

        var loan = new Loan
        {
            EmployeeId = request.EmployeeId,
            Amount = request.Amount,
            LoanType = type,
            InstallmentCount = request.InstallmentCount,
            FirstDueDate = request.FirstDueDate ?? DateTime.Today.AddDays(7),
            LoanDate = request.LoanDate ?? DateTime.Today,
            Notes = request.Notes?.Trim() ?? string.Empty
        };

        // LoanService.CreateLoanAsync
        loan.InstallmentAmount = Math.Round(loan.Amount / loan.InstallmentCount, 2);
        loan.InstallmentWeeks = loan.InstallmentCount;
        loan.PaidAmount = 0;
        loan.IsFullyPaid = false;
        loan.Status = LoanStatus.Active;
        loan.FirstDueDate = loan.FirstDueDate.Date;

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _context.Loans.Add(loan);
            await _context.SaveChangesAsync(cancellationToken);

            var due = loan.FirstDueDate;
            decimal allocated = 0;
            for (var i = 1; i <= loan.InstallmentCount; i++)
            {
                var amount = i == loan.InstallmentCount
                    ? loan.Amount - allocated
                    : loan.InstallmentAmount;
                allocated += amount;

                _context.LoanInstallments.Add(new LoanInstallment
                {
                    LoanId = loan.LoanId,
                    SequenceNumber = i,
                    DueDate = due,
                    AmountDue = amount,
                    AmountPaid = 0,
                    Status = InstallmentStatus.Due
                });

                due = loan.LoanType == LoanType.Monthly ? due.AddMonths(1) : due.AddDays(7);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }

        await _audit.LogAsync("Create", "Loan", loan.LoanId, $"مبلغ {loan.Amount} على {loan.InstallmentCount} أقساط");
        return ToDto(loan, employee.Name);
    }

    public async Task<LoanDto?> UpdateNotesAsync(int id, UpdateLoanRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.AddLoan, cancellationToken);

        if (request.Notes != null && request.Notes.Trim().Length > 200)
            throw new ValidationException("الملاحظات يجب ألا تتجاوز 200 حرف");

        var existing = await _context.Loans.Include(l => l.Employee)
            .FirstOrDefaultAsync(l => l.LoanId == id, cancellationToken);
        if (existing == null) return null;

        existing.Notes = request.Notes?.Trim() ?? string.Empty;
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Update", "Loan", id, "تحديث الملاحظات");
        return ToDto(existing, existing.Employee?.Name ?? "-");
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.AddLoan, cancellationToken);

        var entity = await _context.Loans.Include(l => l.Installments).Include(l => l.Payments)
            .FirstOrDefaultAsync(l => l.LoanId == id, cancellationToken);
        if (entity == null) return false;

        _context.LoanPayments.RemoveRange(entity.Payments);
        _context.LoanInstallments.RemoveRange(entity.Installments);
        _context.Loans.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Delete", "Loan", id, null);
        return true;
    }

    // ---------------------------------------------------------------- payments

    public async Task<LoanPaymentDto> PayInstallmentAsync(int installmentId, PayInstallmentRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.PayInstallment, cancellationToken);

        // PaymentDialog rules
        if (request.Amount <= 0)
            throw new ValidationException("المبلغ يجب أن يكون أكبر من صفر");
        var amount = Math.Round(request.Amount, 2);
        var paymentDate = request.PaymentDate ?? DateTime.Today;
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var payment = await ApplyPaymentAsync(installmentId, amount, paymentDate, notes, LoanPaymentSource.Manual, null, cancellationToken);
            await tx.CommitAsync(cancellationToken);
            await _audit.LogAsync("PayInstallment", "LoanPayment", payment.LoanPaymentId,
                $"قسط {installmentId} مبلغ {amount}");
            return ToPaymentDto(payment);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// WPF LoanService.PayInstallmentAsync core. No permission check and no transaction: the caller
    /// (manual payment or payroll distribution) owns the transaction on the shared context.
    /// </summary>
    public async Task<LoanPayment> ApplyPaymentAsync(
        int installmentId,
        decimal amount,
        DateTime paymentDate,
        string? notes,
        LoanPaymentSource source,
        int? payrollItemId,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
            throw new ValidationException("مبلغ التسديد يجب أن يكون أكبر من صفر");

        var installment = await _context.LoanInstallments
            .Include(i => i.Loan)
            .FirstOrDefaultAsync(i => i.InstallmentId == installmentId, cancellationToken)
            ?? throw new KeyNotFoundException("القسط غير موجود");

        var remaining = installment.AmountDue - installment.AmountPaid;
        if (amount > remaining)
            throw new ValidationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

        // Prevent double payroll deduction for same installment+payroll item
        if (payrollItemId.HasValue)
        {
            var exists = await _context.LoanPayments.AnyAsync(p =>
                p.InstallmentId == installmentId && p.PayrollItemId == payrollItemId, cancellationToken);
            if (exists)
                throw new ValidationException("تم اقتطاع هذا القسط من نفس بند الراتب مسبقاً");
        }

        var payment = new LoanPayment
        {
            LoanId = installment.LoanId,
            InstallmentId = installmentId,
            Amount = amount,
            PaymentDate = paymentDate,
            Source = source,
            PayrollItemId = payrollItemId,
            CreatedByAdminId = _currentUser.AdminId,
            Notes = notes
        };

        _context.LoanPayments.Add(payment);
        installment.AmountPaid += amount;
        RefreshInstallmentStatus(installment);

        var loan = installment.Loan!;
        await _context.SaveChangesAsync(cancellationToken);

        loan.PaidAmount = await _context.LoanPayments.Where(p => p.LoanId == loan.LoanId).SumAsync(p => p.Amount, cancellationToken);
        loan.IsFullyPaid = loan.PaidAmount >= loan.Amount;
        loan.Status = loan.IsFullyPaid ? LoanStatus.FullyPaid : LoanStatus.Active;
        await _context.SaveChangesAsync(cancellationToken);

        return payment;
    }

    /// <summary>WPF LoanService.RefreshInstallmentStatusesAsync.</summary>
    private static void RefreshInstallmentStatus(LoanInstallment installment)
    {
        if (installment.AmountPaid <= 0)
            installment.Status = installment.DueDate.Date < DateTime.Today ? InstallmentStatus.Overdue : InstallmentStatus.Due;
        else if (installment.AmountPaid >= installment.AmountDue)
            installment.Status = InstallmentStatus.Paid;
        else
            installment.Status = installment.DueDate.Date < DateTime.Today ? InstallmentStatus.Overdue : InstallmentStatus.PartiallyPaid;
    }

    /// <summary>WPF LoanService.GetDueInstallmentsForPayrollAsync.</summary>
    public async Task<List<LoanInstallment>> GetDueInstallmentsForPayrollAsync(
        int employeeId,
        LoanType loanType,
        DateTime periodStart,
        DateTime periodEnd,
        bool track,
        CancellationToken cancellationToken = default)
    {
        var endExclusive = periodEnd.Date.AddDays(1);
        var query = _context.LoanInstallments.Include(i => i.Loan).AsQueryable();
        if (!track) query = query.AsNoTracking();

        return await query
            .Where(i => i.Loan!.EmployeeId == employeeId
                        && i.Loan.Status == LoanStatus.Active
                        && i.Loan.LoanType == loanType
                        && i.AmountPaid < i.AmountDue
                        && i.DueDate < endExclusive)
            .OrderBy(i => i.DueDate)
            .ThenBy(i => i.SequenceNumber)
            .ToListAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- mapping

    private static void CopyLoan(Loan l, string employeeName, LoanDto dto)
    {
        dto.LoanId = l.LoanId;
        dto.EmployeeId = l.EmployeeId;
        dto.EmployeeName = employeeName;
        dto.Amount = l.Amount;
        dto.LoanType = l.LoanType;
        dto.LoanTypeText = l.LoanType == LoanType.Weekly ? "أسبوعي" : "شهري";
        dto.InstallmentCount = l.InstallmentCount;
        dto.InstallmentAmount = l.InstallmentAmount;
        dto.FirstDueDate = l.FirstDueDate;
        dto.PaidAmount = l.PaidAmount;
        dto.Remaining = l.Amount - l.PaidAmount;
        dto.LoanDate = l.LoanDate;
        dto.Status = l.Status;
        dto.IsFullyPaid = l.IsFullyPaid;
        dto.Notes = l.Notes;
    }

    private static LoanDto ToDto(Loan l, string employeeName)
    {
        var dto = new LoanDto();
        CopyLoan(l, employeeName, dto);
        return dto;
    }

    private static InstallmentDto ToInstallmentDto(LoanInstallment i, int employeeId, string employeeName) => new()
    {
        InstallmentId = i.InstallmentId,
        LoanId = i.LoanId,
        EmployeeId = employeeId,
        EmployeeName = employeeName,
        SequenceNumber = i.SequenceNumber,
        DueDate = i.DueDate,
        AmountDue = i.AmountDue,
        AmountPaid = i.AmountPaid,
        Remaining = i.Remaining,
        Status = i.Status
    };

    private static LoanPaymentDto ToPaymentDto(LoanPayment p) => new()
    {
        LoanPaymentId = p.LoanPaymentId,
        LoanId = p.LoanId,
        InstallmentId = p.InstallmentId,
        Amount = p.Amount,
        PaymentDate = p.PaymentDate,
        Source = p.Source,
        PayrollItemId = p.PayrollItemId,
        Notes = p.Notes
    };
}
