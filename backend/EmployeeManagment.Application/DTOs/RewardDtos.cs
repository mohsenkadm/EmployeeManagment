using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Application.DTOs;

public class PointTypeDto
{
    public int PointTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DefaultValue { get; set; }
    public PointEffect Effect { get; set; }
    public PointCategory Category { get; set; }
    public bool IsActive { get; set; }
}

public class PointLedgerDto
{
    public int PointLedgerId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int? PointTypeId { get; set; }
    public string? PointTypeName { get; set; }
    public int Points { get; set; }
    public int SignedPoints { get; set; }
    public PointEffect Effect { get; set; }
    public PointSource Source { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Year { get; set; }
}

public class PointLedgerResultDto
{
    public int Year { get; set; }
    public List<PointLedgerDto> Items { get; set; } = new();

    /// <summary>Sum of signed points of the returned items (WPF StatPoints).</summary>
    public int TotalSignedPoints { get; set; }
}

public class AddPointsRequest
{
    public int EmployeeId { get; set; }
    public int PointTypeId { get; set; }

    /// <summary>Must be &gt; 0. The effect (add/subtract) comes from the point type.</summary>
    public int Points { get; set; }

    public string? Reason { get; set; }
}

public class PointBalanceDto
{
    public int EmployeeId { get; set; }
    public int? Year { get; set; }
    public int Balance { get; set; }
}

public class AnnualRewardPayoutDto
{
    public int AnnualRewardPayoutId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int PointsUsed { get; set; }
    public decimal PointPriceSnapshot { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Remaining { get; set; }
    public RewardPayoutStatus Status { get; set; }
    public DateTime CalculatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public class RewardPayoutListDto
{
    public int Year { get; set; }
    public List<AnnualRewardPayoutDto> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalRemaining { get; set; }
}

public class CalculateRewardRequest
{
    public int EmployeeId { get; set; }
    public int Year { get; set; }

    /// <summary>Requires RecalculateRewards; not allowed after payments started.</summary>
    public bool ForceRecalculate { get; set; }
}

public class CalculateAllRewardsRequest
{
    public int Year { get; set; }
}

public class PayRewardRequest
{
    public decimal Amount { get; set; }

    /// <summary>Defaults to today.</summary>
    public DateTime? PaymentDate { get; set; }

    public string? Notes { get; set; }
}

public class RewardPaymentDto
{
    public int RewardPaymentId { get; set; }
    public int AnnualRewardPayoutId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string? Notes { get; set; }
    public decimal PayoutPaidAmount { get; set; }
    public decimal PayoutRemaining { get; set; }
    public RewardPayoutStatus PayoutStatus { get; set; }
}
