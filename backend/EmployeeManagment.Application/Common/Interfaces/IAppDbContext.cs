using EmployeeManagment.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Employee> Employees { get; }
    DbSet<Attendance> Attendances { get; }
    DbSet<Loan> Loans { get; }
    DbSet<LoanInstallment> LoanInstallments { get; }
    DbSet<LoanPayment> LoanPayments { get; }
    DbSet<Leave> Leaves { get; }
    DbSet<AnnualReward> AnnualRewards { get; }
    DbSet<Admin> Admins { get; }
    DbSet<SystemSettings> SystemSettings { get; }
    DbSet<LateDeductionRule> LateDeductionRules { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<PayrollItem> PayrollItems { get; }
    DbSet<SalaryPayment> SalaryPayments { get; }
    DbSet<PointTypeDefinition> PointTypeDefinitions { get; }
    DbSet<PointLedger> PointLedgers { get; }
    DbSet<PointPriceHistory> PointPriceHistories { get; }
    DbSet<AnnualRewardPayout> AnnualRewardPayouts { get; }
    DbSet<RewardPayment> RewardPayments { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
