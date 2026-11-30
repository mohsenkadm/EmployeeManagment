using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly IAuditService _audit;

    public AuthService(AppDbContext context, IAuditService audit)
    {
        _context = context;
        _audit = audit;
    }

    public async Task<AdminInfoDto?> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var admin = await _context.Admins.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Username == username && a.IsActive, cancellationToken);

        if (admin != null && BCrypt.Net.BCrypt.Verify(password, admin.PasswordHash))
        {
            await _audit.LogAsync("Login", "Admin", admin.AdminId, $"تسجيل دخول: {admin.Username}", admin.AdminId, admin.Username);

            return new AdminInfoDto
            {
                AdminId = admin.AdminId,
                Username = admin.Username,
                FullName = admin.FullName,
                Permissions = AdminPermissionMapper.GetGranted(admin)
            };
        }

        return null;
    }
}
