using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class LoanService
{
    public async Task<Loan> CreateLoanAsync(Loan loan)
    {
        PermissionService.Require(AppPermission.AddLoan);

        if (loan.InstallmentCount <= 0)
            throw new InvalidOperationException("عدد الأقساط يجب أن يكون أكبر من صفر");

        loan.InstallmentAmount = Math.Round(loan.Amount / loan.InstallmentCount, 2);
        loan.InstallmentWeeks = loan.InstallmentCount;
        loan.PaidAmount = 0;
        loan.IsFullyPaid = false;
        loan.Status = LoanStatus.Active;
        loan.FirstDueDate = loan.FirstDueDate.Date;

        using var context = new AppDbContext();
        using var tx = await context.Database.BeginTransactionAsync();

        try
        {
            context.Loans.Add(loan);
            await context.SaveChangesAsync();

            var due = loan.FirstDueDate;
            decimal allocated = 0;
            for (int i = 1; i <= loan.InstallmentCount; i++)
            {
                var amount = i == loan.InstallmentCount
                    ? loan.Amount - allocated
                    : loan.InstallmentAmount;
                allocated += amount;

                context.LoanInstallments.Add(new LoanInstallment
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

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            await AuditService.LogAsync("Create", "Loan", loan.LoanId, $"مبلغ {loan.Amount} على {loan.InstallmentCount} أقساط");
            return loan;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task RefreshInstallmentStatusesAsync(AppDbContext context, LoanInstallment installment)
    {
        if (installment.AmountPaid <= 0)
            installment.Status = installment.DueDate.Date < DateTime.Today ? InstallmentStatus.Overdue : InstallmentStatus.Due;
        else if (installment.AmountPaid >= installment.AmountDue)
            installment.Status = InstallmentStatus.Paid;
        else
            installment.Status = installment.DueDate.Date < DateTime.Today ? InstallmentStatus.Overdue : InstallmentStatus.PartiallyPaid;
    }

    public async Task<LoanPayment> PayInstallmentAsync(int installmentId, decimal amount, DateTime paymentDate, string? notes, LoanPaymentSource source = LoanPaymentSource.Manual, int? payrollItemId = null, AppDbContext? externalContext = null)
    {
        if (source == LoanPaymentSource.Manual)
            PermissionService.Require(AppPermission.PayInstallment);

        if (amount <= 0)
            throw new InvalidOperationException("مبلغ التسديد يجب أن يكون أكبر من صفر");

        var ownsContext = externalContext == null;
        var context = externalContext ?? new AppDbContext();
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (ownsContext)
            tx = await context.Database.BeginTransactionAsync();

        try
        {
            var installment = await context.LoanInstallments
                .Include(i => i.Loan)
                .FirstAsync(i => i.InstallmentId == installmentId);

            var remaining = installment.AmountDue - installment.AmountPaid;
            if (amount > remaining)
                throw new InvalidOperationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

            // Prevent double payroll deduction for same installment+payroll item
            if (payrollItemId.HasValue)
            {
                var exists = await context.LoanPayments.AnyAsync(p =>
                    p.InstallmentId == installmentId && p.PayrollItemId == payrollItemId);
                if (exists)
                    throw new InvalidOperationException("تم اقتطاع هذا القسط من نفس بند الراتب مسبقاً");
            }

            var payment = new LoanPayment
            {
                LoanId = installment.LoanId,
                InstallmentId = installmentId,
                Amount = amount,
                PaymentDate = paymentDate,
                Source = source,
                PayrollItemId = payrollItemId,
                CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
                Notes = notes
            };

            context.LoanPayments.Add(payment);
            installment.AmountPaid += amount;
            await RefreshInstallmentStatusesAsync(context, installment);

            var loan = installment.Loan!;
            loan.PaidAmount = await context.LoanPayments
                .Where(p => p.LoanId == loan.LoanId)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;
            // include current unsaved payment
            loan.PaidAmount += 0; // already tracked via Add; recalculate after save
            await context.SaveChangesAsync();

            loan.PaidAmount = await context.LoanPayments.Where(p => p.LoanId == loan.LoanId).SumAsync(p => p.Amount);
            loan.IsFullyPaid = loan.PaidAmount >= loan.Amount;
            loan.Status = loan.IsFullyPaid ? LoanStatus.FullyPaid : LoanStatus.Active;
            await context.SaveChangesAsync();

            if (tx != null)
                await tx.CommitAsync();

            if (ownsContext)
                await AuditService.LogAsync("PayInstallment", "LoanPayment", payment.LoanPaymentId,
                    $"قسط {installmentId} مبلغ {amount}");

            return payment;
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            throw;
        }
        finally
        {
            if (ownsContext) await context.DisposeAsync();
        }
    }

    public async Task<List<LoanInstallment>> GetDueInstallmentsForPayrollAsync(AppDbContext context, int employeeId, LoanType loanType, DateTime periodStart, DateTime periodEnd)
    {
        return await context.LoanInstallments
            .Include(i => i.Loan)
            .Where(i => i.Loan!.EmployeeId == employeeId
                        && i.Loan.Status == LoanStatus.Active
                        && i.Loan.LoanType == loanType
                        && i.AmountPaid < i.AmountDue
                        && i.DueDate.Date <= periodEnd.Date)
            .OrderBy(i => i.DueDate)
            .ThenBy(i => i.SequenceNumber)
            .ToListAsync();
    }
}
