using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF RewardService + RewardsView payout logic.</summary>
public class RewardService : IRewardService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public RewardService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<RewardPayoutListDto> GetPayoutsAsync(int year, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ViewRewards, cancellationToken);

        var items = await _context.AnnualRewardPayouts.AsNoTracking()
            .Include(p => p.Employee)
            .Where(p => p.Year == year)
            .OrderBy(p => p.Employee!.Name)
            .ToListAsync(cancellationToken);

        return new RewardPayoutListDto
        {
            Year = year,
            Items = items.Select(p => ToDto(p, p.Employee?.Name ?? "-")).ToList(),
            TotalAmount = items.Sum(p => p.TotalAmount),
            TotalPaid = items.Sum(p => p.PaidAmount),
            TotalRemaining = items.Sum(p => p.Remaining)
        };
    }

    public async Task<AnnualRewardPayoutDto> CalculateAsync(CalculateRewardRequest request, CancellationToken cancellationToken = default)
    {
        var payout = await CalculateInternalAsync(request.EmployeeId, request.Year, request.ForceRecalculate, cancellationToken);
        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == payout.EmployeeId, cancellationToken);
        return ToDto(payout, employee?.Name ?? "-");
    }

    private async Task<AnnualRewardPayout> CalculateInternalAsync(int employeeId, int year, bool forceRecalculate, CancellationToken cancellationToken)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ViewRewards, cancellationToken);

        if (year < 2000 || year > 2200)
            throw new ValidationException("السنة غير صالحة");

        var employeeExists = await _context.Employees.AnyAsync(e => e.EmployeeId == employeeId, cancellationToken);
        if (!employeeExists)
            throw new KeyNotFoundException("الموظف غير موجود.");

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existing = await _context.AnnualRewardPayouts
                .FirstOrDefaultAsync(p => p.EmployeeId == employeeId && p.Year == year, cancellationToken);

            if (existing != null)
            {
                if (!forceRecalculate)
                    throw new ValidationException("تم احتساب مكافأة هذا الموظف لهذه السنة مسبقاً");
                await _currentUser.RequirePermissionAsync(AppPermission.RecalculateRewards, cancellationToken);
                if (existing.PaidAmount > 0)
                    throw new ValidationException("لا يمكن إعادة الاحتساب بعد بدء التسديد");
                _context.AnnualRewardPayouts.Remove(existing);
                await _context.SaveChangesAsync(cancellationToken);
            }

            var settings = await _context.SystemSettings.AsNoTracking()
                               .FirstOrDefaultAsync(s => s.SettingsId == 1, cancellationToken)
                           ?? new SystemSettings();
            var points = await _context.PointLedgers.AsNoTracking()
                .Where(p => p.EmployeeId == employeeId && p.Year == year)
                .ToListAsync(cancellationToken);
            var balance = Math.Max(0, points.Sum(p => p.SignedPoints));
            var total = Math.Round(balance * settings.PointPrice, 2);

            var payout = new AnnualRewardPayout
            {
                EmployeeId = employeeId,
                Year = year,
                PointsUsed = balance,
                PointPriceSnapshot = settings.PointPrice,
                TotalAmount = total,
                PaidAmount = 0,
                Status = RewardPayoutStatus.Calculated,
                CalculatedAt = DateTime.Now,
                CalculatedByAdminId = _currentUser.AdminId
            };

            _context.AnnualRewardPayouts.Add(payout);
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _audit.LogAsync("CalculateReward", "AnnualRewardPayout", payout.AnnualRewardPayoutId,
                $"موظف {employeeId} سنة {year}: {balance}×{settings.PointPrice}={total}");
            return payout;
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<int> CalculateAllForYearAsync(int year, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ViewRewards, cancellationToken);

        var employees = await _context.Employees.AsNoTracking()
            .Where(e => e.IsActive)
            .Select(e => e.EmployeeId)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var id in employees)
        {
            var exists = await _context.AnnualRewardPayouts.AnyAsync(p => p.EmployeeId == id && p.Year == year, cancellationToken);
            if (exists) continue;
            await CalculateInternalAsync(id, year, false, cancellationToken);
            created++;
        }

        return created;
    }

    public async Task<AnnualRewardPayoutDto> ApproveAsync(int payoutId, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ApproveRewards, cancellationToken);

        var payout = await _context.AnnualRewardPayouts.Include(p => p.Employee)
            .FirstOrDefaultAsync(p => p.AnnualRewardPayoutId == payoutId, cancellationToken)
            ?? throw new KeyNotFoundException("المكافأة غير موجودة");

        if (payout.Status == RewardPayoutStatus.Cancelled)
            throw new ValidationException("المكافأة ملغاة");

        payout.Status = RewardPayoutStatus.Approved;
        payout.ApprovedAt = DateTime.Now;
        payout.ApprovedByAdminId = _currentUser.AdminId;
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ApproveReward", "AnnualRewardPayout", payoutId, null);
        return ToDto(payout, payout.Employee?.Name ?? "-");
    }

    public async Task<RewardPaymentDto> PayAsync(int payoutId, PayRewardRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.PayRewards, cancellationToken);

        if (request.Amount <= 0)
            throw new ValidationException("المبلغ غير صالح");
        var amount = Math.Round(request.Amount, 2);
        var paymentDate = request.PaymentDate ?? DateTime.Today;
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var payout = await _context.AnnualRewardPayouts
                .FirstOrDefaultAsync(p => p.AnnualRewardPayoutId == payoutId, cancellationToken)
                ?? throw new KeyNotFoundException("المكافأة غير موجودة");

            if (payout.Status is RewardPayoutStatus.Calculated or RewardPayoutStatus.Cancelled)
                throw new ValidationException("يجب اعتماد المكافأة قبل التسديد");

            var remaining = payout.TotalAmount - payout.PaidAmount;
            if (amount > remaining)
                throw new ValidationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

            var payment = new RewardPayment
            {
                AnnualRewardPayoutId = payoutId,
                Amount = amount,
                PaymentDate = paymentDate,
                CreatedByAdminId = _currentUser.AdminId,
                Notes = notes
            };
            _context.RewardPayments.Add(payment);
            payout.PaidAmount += amount;
            payout.Status = payout.PaidAmount >= payout.TotalAmount
                ? RewardPayoutStatus.FullyPaid
                : RewardPayoutStatus.PartiallyPaid;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            await _audit.LogAsync("PayReward", "RewardPayment", payment.RewardPaymentId, $"مبلغ {amount}");

            return new RewardPaymentDto
            {
                RewardPaymentId = payment.RewardPaymentId,
                AnnualRewardPayoutId = payment.AnnualRewardPayoutId,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                Notes = payment.Notes,
                PayoutPaidAmount = payout.PaidAmount,
                PayoutRemaining = payout.Remaining,
                PayoutStatus = payout.Status
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static AnnualRewardPayoutDto ToDto(AnnualRewardPayout p, string employeeName) => new()
    {
        AnnualRewardPayoutId = p.AnnualRewardPayoutId,
        EmployeeId = p.EmployeeId,
        EmployeeName = employeeName,
        Year = p.Year,
        PointsUsed = p.PointsUsed,
        PointPriceSnapshot = p.PointPriceSnapshot,
        TotalAmount = p.TotalAmount,
        PaidAmount = p.PaidAmount,
        Remaining = p.Remaining,
        Status = p.Status,
        CalculatedAt = p.CalculatedAt,
        ApprovedAt = p.ApprovedAt
    };
}
