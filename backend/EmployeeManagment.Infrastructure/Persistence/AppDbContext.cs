using Microsoft.EntityFrameworkCore;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;

namespace EmployeeManagment.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public DbSet<Employee> Employees { get; set; }
    public DbSet<Attendance> Attendances { get; set; }
    public DbSet<Loan> Loans { get; set; }
    public DbSet<LoanInstallment> LoanInstallments { get; set; }
    public DbSet<LoanPayment> LoanPayments { get; set; }
    public DbSet<Leave> Leaves { get; set; }
    public DbSet<AnnualReward> AnnualRewards { get; set; }
    public DbSet<Admin> Admins { get; set; }
    public DbSet<SystemSettings> SystemSettings { get; set; }
    public DbSet<LateDeductionRule> LateDeductionRules { get; set; }
    public DbSet<PayrollRun> PayrollRuns { get; set; }
    public DbSet<PayrollItem> PayrollItems { get; set; }
    public DbSet<SalaryPayment> SalaryPayments { get; set; }
    public DbSet<PointTypeDefinition> PointTypeDefinitions { get; set; }
    public DbSet<PointLedger> PointLedgers { get; set; }
    public DbSet<PointPriceHistory> PointPriceHistories { get; set; }
    public DbSet<AnnualRewardPayout> AnnualRewardPayouts { get; set; }
    public DbSet<RewardPayment> RewardPayments { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.Salary).HasColumnType("decimal(18,2)");
            entity.Property(e => e.LateDeductionAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.OvertimeHourAmount).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.Property(e => e.ExtraHours).HasColumnType("decimal(18,2)");
            entity.Property(e => e.WorkedHours).HasColumnType("decimal(18,2)");
            entity.Property(e => e.LateDeductionValue).HasColumnType("decimal(18,2)");
            entity.Property(e => e.OvertimeBonusValue).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => new { e.EmployeeId, e.Date }).IsUnique();
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.InstallmentAmount).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<LoanInstallment>(entity =>
        {
            entity.Property(e => e.AmountDue).HasColumnType("decimal(18,2)");
            entity.Property(e => e.AmountPaid).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => new { e.LoanId, e.SequenceNumber }).IsUnique();
            entity.HasOne(e => e.Loan)
                .WithMany(l => l.Installments)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LoanPayment>(entity =>
        {
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.HasOne(e => e.Loan)
                .WithMany(l => l.Payments)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Installment)
                .WithMany(i => i.Payments)
                .HasForeignKey(e => e.InstallmentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.PayrollItem)
                .WithMany(p => p.LoanPayments)
                .HasForeignKey(e => e.PayrollItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.HasIndex(e => new { e.PeriodType, e.PeriodStart, e.PeriodEnd }).IsUnique();
        });

        modelBuilder.Entity<PayrollItem>(entity =>
        {
            entity.Property(e => e.BaseSalary).HasColumnType("decimal(18,2)");
            entity.Property(e => e.LateDeductions).HasColumnType("decimal(18,2)");
            entity.Property(e => e.OvertimeBonuses).HasColumnType("decimal(18,2)");
            entity.Property(e => e.LoanDeductions).HasColumnType("decimal(18,2)");
            entity.Property(e => e.OtherDeductions).HasColumnType("decimal(18,2)");
            entity.Property(e => e.OtherAdditions).HasColumnType("decimal(18,2)");
            entity.Property(e => e.NetSalary).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => new { e.PayrollRunId, e.EmployeeId }).IsUnique();
            entity.HasOne(e => e.PayrollRun)
                .WithMany(r => r.Items)
                .HasForeignKey(e => e.PayrollRunId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Employee)
                .WithMany(emp => emp.PayrollItems)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SalaryPayment>(entity =>
        {
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.HasOne(e => e.PayrollItem)
                .WithMany(p => p.Payments)
                .HasForeignKey(e => e.PayrollItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RewardPayment>(entity =>
        {
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.HasOne(e => e.AnnualRewardPayout)
                .WithMany(p => p.Payments)
                .HasForeignKey(e => e.AnnualRewardPayoutId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SystemSettings>(entity =>
        {
            entity.Property(e => e.DefaultLateDeductionAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.DefaultOvertimeHourAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PointPrice).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<LateDeductionRule>(entity =>
        {
            entity.Property(e => e.DeductionAmount).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<PointLedger>(entity =>
        {
            entity.HasIndex(e => e.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        });

        modelBuilder.Entity<PointPriceHistory>(entity =>
        {
            entity.Property(e => e.PricePerPoint).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<AnnualRewardPayout>(entity =>
        {
            entity.Property(e => e.PointPriceSnapshot).HasColumnType("decimal(18,2)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => new { e.EmployeeId, e.Year }).IsUnique();
        });

        // Default admin — Password: admin123
        modelBuilder.Entity<Admin>().HasData(
            new Admin
            {
                AdminId = 1,
                Username = "admin",
                PasswordHash = "$2a$11$xPQP8Vh9FYZxZQ7HvHd1/.jKBLKZvvPvB/YVVcYKYH8lhGKmqE8TO",
                FullName = "مدير النظام",
                CanAccessEmployees = true,
                CanAccessAttendance = true,
                CanAccessLoans = true,
                CanAccessLeaves = true,
                CanAccessRewards = true,
                CanAccessReports = true,
                CanAccessPayroll = true,
                CanAccessSettings = true,
                CanManageAdmins = true,
                CanAddEmployee = true,
                CanEditEmployee = true,
                CanDeleteEmployee = true,
                CanRecordAttendance = true,
                CanEditAttendance = true,
                CanDeleteAttendance = true,
                CanAddLoan = true,
                CanPayInstallment = true,
                CanDistributePayroll = true,
                CanPaySalary = true,
                CanAddPoints = true,
                CanDeductPoints = true,
                CanApproveRewards = true,
                CanPayRewards = true,
                CanExportReports = true,
                CanRecalculateRewards = true,
                CanManageLeaves = true,
                IsActive = true,
                CreatedDate = new DateTime(2024, 1, 1)
            }
        );

        modelBuilder.Entity<SystemSettings>().HasData(
            new SystemSettings
            {
                SettingsId = 1,
                WorkStartTime = new TimeSpan(7, 0, 0),
                WorkEndTime = new TimeSpan(15, 0, 0),
                LateGraceMinutes = 15,
                DefaultLateDeductionAmount = 5000m,
                DefaultOvertimeHourAmount = 5000m,
                OvertimeGraceMinutes = 40,
                PointPrice = 1000m,
                UpdatedAt = new DateTime(2024, 1, 1)
            }
        );

        modelBuilder.Entity<LateDeductionRule>().HasData(
            new LateDeductionRule { RuleId = 1, FromMinutes = 1, ToMinutes = 60, DeductionAmount = 5000m, SortOrder = 1, IsActive = true },
            new LateDeductionRule { RuleId = 2, FromMinutes = 61, ToMinutes = 120, DeductionAmount = 10000m, SortOrder = 2, IsActive = true },
            new LateDeductionRule { RuleId = 3, FromMinutes = 121, ToMinutes = 180, DeductionAmount = 15000m, SortOrder = 3, IsActive = true },
            new LateDeductionRule { RuleId = 4, FromMinutes = 181, ToMinutes = null, DeductionAmount = 20000m, SortOrder = 4, IsActive = true }
        );

        modelBuilder.Entity<PointTypeDefinition>().HasData(
            new PointTypeDefinition { PointTypeId = 1, Name = "حضور يومي", Description = "نقطة تلقائية لكل يوم حضور", DefaultValue = 1, Effect = PointEffect.Add, Category = PointCategory.Positive, IsActive = true },
            new PointTypeDefinition { PointTypeId = 2, Name = "تقدير العمل", Description = "نقاط تقدير الأداء", DefaultValue = 5, Effect = PointEffect.Add, Category = PointCategory.Positive, IsActive = true },
            new PointTypeDefinition { PointTypeId = 3, Name = "عقوبة", Description = "خصم نقاط عقوبة", DefaultValue = 1, Effect = PointEffect.Subtract, Category = PointCategory.Penalty, IsActive = true },
            new PointTypeDefinition { PointTypeId = 4, Name = "نقاط إدارية", Description = "نقاط خاصة بالإداريين", DefaultValue = 1, Effect = PointEffect.Add, Category = PointCategory.Administrative, IsActive = true },
            new PointTypeDefinition { PointTypeId = 5, Name = "الصلاة والصيام", Description = "نقاط تقييم الصلاة والصيام", DefaultValue = 1, Effect = PointEffect.Add, Category = PointCategory.Positive, IsActive = true }
        );

        modelBuilder.Entity<PointPriceHistory>().HasData(
            new PointPriceHistory
            {
                PointPriceHistoryId = 1,
                PricePerPoint = 1000m,
                EffectiveFrom = new DateTime(2024, 1, 1),
                Notes = "السعر الابتدائي"
            }
        );
    }
}
