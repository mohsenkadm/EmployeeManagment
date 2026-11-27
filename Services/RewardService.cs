using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class RewardService
{
    private readonly PointsService _pointsService = new();

    public async Task<AnnualRewardPayout> CalculateAsync(int employeeId, int year, bool forceRecalculate = false)
    {
        PermissionService.Require(AppPermission.ViewRewards);

        using var context = new AppDbContext();
        var existing = await context.AnnualRewardPayouts
            .FirstOrDefaultAsync(p => p.EmployeeId == employeeId && p.Year == year);

        if (existing != null)
        {
            if (!forceRecalculate)
                throw new InvalidOperationException("تم احتساب مكافأة هذا الموظف لهذه السنة مسبقاً");
            PermissionService.Require(AppPermission.RecalculateRewards);
            if (existing.PaidAmount > 0)
                throw new InvalidOperationException("لا يمكن إعادة الاحتساب بعد بدء التسديد");
            context.AnnualRewardPayouts.Remove(existing);
            await context.SaveChangesAsync();
        }

        var settings = await context.SystemSettings.FirstAsync(s => s.SettingsId == 1);
        var points = await context.PointLedgers
            .Where(p => p.EmployeeId == employeeId && p.Year == year)
            .ToListAsync();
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
            CalculatedByAdminId = AuthService.CurrentAdmin?.AdminId
        };

        context.AnnualRewardPayouts.Add(payout);
        await context.SaveChangesAsync();
        await AuditService.LogAsync("CalculateReward", "AnnualRewardPayout", payout.AnnualRewardPayoutId,
            $"موظف {employeeId} سنة {year}: {balance}×{settings.PointPrice}={total}");
        return payout;
    }

    public async Task ApproveAsync(int payoutId)
    {
        PermissionService.Require(AppPermission.ApproveRewards);
        using var context = new AppDbContext();
        var payout = await context.AnnualRewardPayouts.FirstAsync(p => p.AnnualRewardPayoutId == payoutId);
        if (payout.Status == RewardPayoutStatus.Cancelled)
            throw new InvalidOperationException("المكافأة ملغاة");
        payout.Status = RewardPayoutStatus.Approved;
        payout.ApprovedAt = DateTime.Now;
        payout.ApprovedByAdminId = AuthService.CurrentAdmin?.AdminId;
        await context.SaveChangesAsync();
        await AuditService.LogAsync("ApproveReward", "AnnualRewardPayout", payoutId, null);
    }

    public async Task<RewardPayment> PayAsync(int payoutId, decimal amount, DateTime paymentDate, string? notes)
    {
        PermissionService.Require(AppPermission.PayRewards);
        if (amount <= 0) throw new InvalidOperationException("المبلغ غير صالح");

        using var context = new AppDbContext();
        using var tx = await context.Database.BeginTransactionAsync();
        try
        {
            var payout = await context.AnnualRewardPayouts.FirstAsync(p => p.AnnualRewardPayoutId == payoutId);
            if (payout.Status is RewardPayoutStatus.Calculated or RewardPayoutStatus.Cancelled)
                throw new InvalidOperationException("يجب اعتماد المكافأة قبل التسديد");

            var remaining = payout.TotalAmount - payout.PaidAmount;
            if (amount > remaining)
                throw new InvalidOperationException($"المبلغ أكبر من المتبقي ({remaining:N2})");

            var payment = new RewardPayment
            {
                AnnualRewardPayoutId = payoutId,
                Amount = amount,
                PaymentDate = paymentDate,
                CreatedByAdminId = AuthService.CurrentAdmin?.AdminId,
                Notes = notes
            };
            context.RewardPayments.Add(payment);
            payout.PaidAmount += amount;
            payout.Status = payout.PaidAmount >= payout.TotalAmount
                ? RewardPayoutStatus.FullyPaid
                : RewardPayoutStatus.PartiallyPaid;

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            await AuditService.LogAsync("PayReward", "RewardPayment", payment.RewardPaymentId, $"مبلغ {amount}");
            return payment;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task CalculateAllForYearAsync(int year)
    {
        using var context = new AppDbContext();
        var employees = await context.Employees.Where(e => e.IsActive).Select(e => e.EmployeeId).ToListAsync();
        foreach (var id in employees)
        {
            var exists = await context.AnnualRewardPayouts.AnyAsync(p => p.EmployeeId == id && p.Year == year);
            if (exists) continue;
            await CalculateAsync(id, year);
        }
    }
}
