using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Infrastructure.Persistence;
using EmployeeManagment.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeManagment.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["ConnectionStrings:DefaultConnection"]
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDashboardService, DashboardService>();

        services.AddScoped<IPointsService, PointsService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IAttendanceRecalculationService, AttendanceRecalculationService>();
        services.AddScoped<FinancialAmountNormalizer>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<ILeaveService, LeaveService>();
        // LoanService is also resolved by its concrete type: PayrollService shares its scoped instance/context
        services.AddScoped<LoanService>();
        services.AddScoped<ILoanService>(sp => sp.GetRequiredService<LoanService>());
        services.AddScoped<IPayrollService, PayrollService>();
        services.AddScoped<IRewardService, RewardService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
