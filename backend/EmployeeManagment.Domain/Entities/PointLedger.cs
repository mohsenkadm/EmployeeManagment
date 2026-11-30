using System.ComponentModel.DataAnnotations;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Domain.Entities;

public class PointLedger
{
    [Key]
    public int PointLedgerId { get; set; }

    public int EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }

    public int? PointTypeId { get; set; }
    public virtual PointTypeDefinition? PointType { get; set; }

    public int Points { get; set; }

    public PointEffect Effect { get; set; } = PointEffect.Add;

    public PointSource Source { get; set; } = PointSource.Manual;

    [MaxLength(100)]
    public string? IdempotencyKey { get; set; }

    [MaxLength(300)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int? CreatedByAdminId { get; set; }

    public int Year { get; set; } = DateTime.Now.Year;

    /// <summary>Signed points contribution (+ add, - subtract).</summary>
    public int SignedPoints => Effect == PointEffect.Add ? Points : -Points;
}
