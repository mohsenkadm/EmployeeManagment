using System.Windows;
using EmployeeManagment.Data;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ThemeService.Initialize();

            using var context = new AppDbContext();
            context.Database.Migrate();

            // Ensure default admin password (admin123) verifies correctly after BCrypt re-enable
            var admin = await context.Admins.FirstOrDefaultAsync(a => a.AdminId == 1);
            if (admin != null && !BCrypt.Net.BCrypt.Verify("admin123", admin.PasswordHash))
            {
                admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123");
                await context.SaveChangesAsync();
            }

            // Upgrade legacy tiny defaults (5) to 5000 scale once
            var settings = await context.SystemSettings.FirstOrDefaultAsync(s => s.SettingsId == 1);
            if (settings != null && settings.DefaultLateDeductionAmount <= 20m)
            {
                settings.DefaultLateDeductionAmount = 5000m;
                settings.DefaultOvertimeHourAmount = 5000m;
                settings.UpdatedAt = DateTime.Now;
            }

            foreach (var emp in await context.Employees.Where(e => e.LateDeductionAmount <= 20m || e.OvertimeHourAmount <= 20m).ToListAsync())
            {
                if (emp.LateDeductionAmount <= 20m) emp.LateDeductionAmount = 5000m;
                if (emp.OvertimeHourAmount <= 20m) emp.OvertimeHourAmount = 5000m;
            }

            foreach (var rule in await context.LateDeductionRules.Where(r => r.DeductionAmount <= 20m).ToListAsync())
                rule.DeductionAmount *= 1000m;

            await context.SaveChangesAsync();

            try
            {
                await new PointsService().MigrateLegacyRewardsAsync();
            }
            catch
            {
                // Legacy migration is best-effort
            }
        }
    }
}
