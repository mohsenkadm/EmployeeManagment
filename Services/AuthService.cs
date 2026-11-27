using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Services;

public class AuthService
{
    private static Admin? _currentAdmin;

    public static Admin? CurrentAdmin => _currentAdmin;

    public static bool IsLoggedIn => _currentAdmin != null;

    public static async Task<Admin?> LoginAsync(string username, string password)
    {
        using var context = new AppDbContext();
        var admin = await context.Admins
            .FirstOrDefaultAsync(a => a.Username == username && a.IsActive);

        if (admin != null && BCrypt.Net.BCrypt.Verify(password, admin.PasswordHash))
        {
            _currentAdmin = admin;
            await AuditService.LogAsync("Login", "Admin", admin.AdminId, $"تسجيل دخول: {admin.Username}");
            return admin;
        }

        return null;
    }

    public static void Logout()
    {
        if (_currentAdmin != null)
        {
            _ = AuditService.LogAsync("Logout", "Admin", _currentAdmin.AdminId, $"تسجيل خروج: {_currentAdmin.Username}");
        }
        _currentAdmin = null;
    }
}
