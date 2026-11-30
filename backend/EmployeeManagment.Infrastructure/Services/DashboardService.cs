using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Replicates the 8 stat-card queries from WPF DashboardView.LoadDashboardAsync (aggregated in SQL).</summary>
public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;

    public DashboardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;

        // All employees (active and inactive), as in WPF
        var totalEmployees = await _context.Employees.AsNoTracking().CountAsync(cancellationToken);

        var todayAttendance = _context.Attendances.AsNoTracking().Where(a => a.Date == today);
        var present = await todayAttendance.CountAsync(a => !a.IsAbsent, cancellationToken);
        var absent = await todayAttendance.CountAsync(a => a.IsAbsent, cancellationToken);
        var late = await todayAttendance.CountAsync(a => !a.IsAbsent && a.LateMinutes > 0, cancellationToken);

        var payrollTotal = await _context.PayrollItems.AsNoTracking().SumAsync(p => p.NetSalary, cancellationToken);
        var payrollPaid = await _context.PayrollItems.AsNoTracking().SumAsync(p => p.PaidAmount, cancellationToken);

        // i.AmountPaid < i.AmountDue && i.DueDate.Date < today  (DueDate.Date < today <=> DueDate < today)
        var overdueInstallments = await _context.LoanInstallments.AsNoTracking()
            .CountAsync(i => i.AmountPaid < i.AmountDue && i.DueDate < today, cancellationToken);

        // Sum(Max(0, TotalAmount - PaidAmount)) for current year
        var rewardsDue = await _context.AnnualRewardPayouts.AsNoTracking()
            .Where(p => p.Year == today.Year && p.TotalAmount > p.PaidAmount)
            .SumAsync(p => p.TotalAmount - p.PaidAmount, cancellationToken);

        return new DashboardStatsDto
        {
            TotalEmployees = totalEmployees,
            PresentToday = present,
            AbsentToday = absent,
            LateToday = late,
            PayrollTotal = payrollTotal,
            PayrollPaid = payrollPaid,
            OverdueInstallments = overdueInstallments,
            RewardsDue = rewardsDue
        };
    }
}
