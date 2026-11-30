using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Infrastructure.Services;

public class AttendanceCalculationResult
{
    public int LateMinutes { get; set; }
    public decimal ExtraHours { get; set; }
    public decimal WorkedHours { get; set; }
    public decimal LateDeductionValue { get; set; }
    public decimal OvertimeBonusValue { get; set; }
    public AttendanceStatus Status { get; set; }
}

public static class AttendanceCalculator
{
    public static AttendanceCalculationResult Calculate(
        DateTime date,
        DateTime? checkIn,
        DateTime? checkOut,
        bool isAbsent,
        SystemSettings settings,
        IReadOnlyList<LateDeductionRule> lateRules,
        decimal employeeLateDeductionFallback,
        decimal employeeOvertimeRate)
    {
        if (isAbsent || checkIn == null)
        {
            return new AttendanceCalculationResult
            {
                Status = AttendanceStatus.Absent,
                LateMinutes = 0,
                ExtraHours = 0,
                WorkedHours = 0,
                LateDeductionValue = 0,
                OvertimeBonusValue = 0
            };
        }

        var workStart = date.Date + settings.WorkStartTime;
        var workEnd = date.Date + settings.WorkEndTime;
        var checkInTime = checkIn.Value;
        var checkOutTime = checkOut ?? workEnd;

        var lateSpan = checkInTime - workStart;
        var lateMinutesRaw = (int)Math.Max(0, Math.Floor(lateSpan.TotalMinutes));
        var lateMinutes = Math.Max(0, lateMinutesRaw - settings.LateGraceMinutes);

        decimal lateDeduction = 0;
        if (lateMinutes > 0)
        {
            var rule = lateRules
                .Where(r => r.IsActive && lateMinutes >= r.FromMinutes && (r.ToMinutes == null || lateMinutes <= r.ToMinutes))
                .OrderBy(r => r.SortOrder)
                .FirstOrDefault();

            lateDeduction = rule?.DeductionAmount ?? employeeLateDeductionFallback;
        }

        var worked = checkOutTime - checkInTime;
        var workedHours = Math.Round((decimal)Math.Max(0, worked.TotalHours), 2);

        var overtimeStart = workEnd.AddMinutes(settings.OvertimeGraceMinutes);
        decimal extraHours = 0;
        decimal overtimeBonus = 0;

        if (checkOutTime > overtimeStart)
        {
            var overtimeSpan = checkOutTime - workEnd;
            // First overtime block starts after grace (e.g. 40 min => 5), then each full hour after that
            var totalOvertimeMinutes = (int)Math.Floor(overtimeSpan.TotalMinutes);
            if (totalOvertimeMinutes >= settings.OvertimeGraceMinutes)
            {
                var remainingAfterFirst = totalOvertimeMinutes - settings.OvertimeGraceMinutes;
                var additionalFullHours = remainingAfterFirst / 60;
                var blocks = 1 + additionalFullHours;
                extraHours = Math.Round(blocks + (remainingAfterFirst % 60) / 60m, 2);
                overtimeBonus = blocks * employeeOvertimeRate;
            }
        }
        else if (checkOutTime > workEnd)
        {
            extraHours = Math.Round((decimal)(checkOutTime - workEnd).TotalHours, 2);
        }

        var status = lateMinutes > 0 ? AttendanceStatus.Late : AttendanceStatus.Present;

        return new AttendanceCalculationResult
        {
            LateMinutes = lateMinutes,
            ExtraHours = extraHours,
            WorkedHours = workedHours,
            LateDeductionValue = lateDeduction,
            OvertimeBonusValue = overtimeBonus,
            Status = status
        };
    }
}
