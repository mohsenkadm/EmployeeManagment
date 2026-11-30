using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

/// <summary>Port of WPF AdminsView / AdminDialog. Every operation requires ManageAdmins.</summary>
public class AdminService : IAdminService
{
    /// <summary>The seeded main administrator that can never be deleted.</summary>
    public const int MainAdminId = 1;

    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public AdminService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<List<AdminDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageAdmins, cancellationToken);
        var admins = await _context.Admins.AsNoTracking().OrderBy(a => a.Username).ToListAsync(cancellationToken);
        return admins.Select(ToDto).ToList();
    }

    public async Task<AdminDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageAdmins, cancellationToken);
        var admin = await _context.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.AdminId == id, cancellationToken);
        return admin == null ? null : ToDto(admin);
    }

    public async Task<AdminDto> CreateAsync(CreateAdminRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageAdmins, cancellationToken);

        var username = request.Username?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(username))
            throw new ValidationException("أدخل اسم المستخدم");
        if (username.Length > 50)
            throw new ValidationException("اسم المستخدم يجب ألا يتجاوز 50 حرف");
        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ValidationException("أدخل كلمة المرور");
        ValidateFullName(request.FullName);

        if (await _context.Admins.AnyAsync(a => a.Username == username, cancellationToken))
            throw new ValidationException("اسم المستخدم موجود مسبقاً");

        var admin = new Admin
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedDate = DateTime.Now
        };
        ApplyFlags(admin, request.FullName, request.IsActive, request.Flags);

        _context.Admins.Add(admin);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Create", "Admin", admin.AdminId, username);
        return ToDto(admin);
    }

    public async Task<AdminDto?> UpdateAsync(int id, UpdateAdminRequest request, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageAdmins, cancellationToken);
        ValidateFullName(request.FullName);

        var existing = await _context.Admins.FirstOrDefaultAsync(a => a.AdminId == id, cancellationToken);
        if (existing == null) return null;

        ApplyFlags(existing, request.FullName, request.IsActive, request.Flags);
        if (!string.IsNullOrWhiteSpace(request.Password))
            existing.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Update", "Admin", id, existing.Username);
        return ToDto(existing);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.ManageAdmins, cancellationToken);

        if (id == MainAdminId)
            throw new ValidationException("لا يمكن حذف المدير الرئيسي");

        var admin = await _context.Admins.FirstOrDefaultAsync(a => a.AdminId == id, cancellationToken);
        if (admin == null) return false;

        _context.Admins.Remove(admin);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Delete", "Admin", id, admin.Username);
        return true;
    }

    private static void ValidateFullName(string? fullName)
    {
        if (fullName != null && fullName.Trim().Length > 100)
            throw new ValidationException("الاسم الكامل يجب ألا يتجاوز 100 حرف");
    }

    /// <summary>WPF AdminDialog.ApplyFlags.</summary>
    private static void ApplyFlags(Admin admin, string? fullName, bool isActive, AdminPermissionFlags? f)
    {
        f ??= new AdminPermissionFlags();
        admin.FullName = fullName?.Trim() ?? string.Empty;
        admin.CanAccessEmployees = f.CanAccessEmployees;
        admin.CanAccessAttendance = f.CanAccessAttendance;
        admin.CanAccessPayroll = f.CanAccessPayroll;
        admin.CanAccessLoans = f.CanAccessLoans;
        admin.CanAccessLeaves = f.CanAccessLeaves;
        admin.CanAccessRewards = f.CanAccessRewards;
        admin.CanAccessReports = f.CanAccessReports;
        admin.CanAccessSettings = f.CanAccessSettings;
        admin.CanManageAdmins = f.CanManageAdmins;
        admin.CanAddEmployee = f.CanAddEmployee;
        admin.CanEditEmployee = f.CanEditEmployee;
        admin.CanDeleteEmployee = f.CanDeleteEmployee;
        admin.CanRecordAttendance = f.CanRecordAttendance;
        admin.CanEditAttendance = f.CanEditAttendance;
        admin.CanDeleteAttendance = f.CanDeleteAttendance;
        admin.CanAddLoan = f.CanAddLoan;
        admin.CanPayInstallment = f.CanPayInstallment;
        admin.CanDistributePayroll = f.CanDistributePayroll;
        admin.CanPaySalary = f.CanPaySalary;
        admin.CanAddPoints = f.CanAddPoints;
        admin.CanDeductPoints = f.CanDeductPoints;
        admin.CanApproveRewards = f.CanApproveRewards;
        admin.CanPayRewards = f.CanPayRewards;
        admin.CanExportReports = f.CanExportReports;
        admin.CanRecalculateRewards = f.CanRecalculateRewards;
        admin.CanManageLeaves = f.CanManageLeaves;
        admin.IsActive = isActive;
    }

    private static AdminDto ToDto(Admin a) => new()
    {
        AdminId = a.AdminId,
        Username = a.Username,
        FullName = a.FullName,
        IsActive = a.IsActive,
        CreatedDate = a.CreatedDate,
        Flags = new AdminPermissionFlags
        {
            CanAccessEmployees = a.CanAccessEmployees,
            CanAccessAttendance = a.CanAccessAttendance,
            CanAccessPayroll = a.CanAccessPayroll,
            CanAccessLoans = a.CanAccessLoans,
            CanAccessLeaves = a.CanAccessLeaves,
            CanAccessRewards = a.CanAccessRewards,
            CanAccessReports = a.CanAccessReports,
            CanAccessSettings = a.CanAccessSettings,
            CanManageAdmins = a.CanManageAdmins,
            CanAddEmployee = a.CanAddEmployee,
            CanEditEmployee = a.CanEditEmployee,
            CanDeleteEmployee = a.CanDeleteEmployee,
            CanRecordAttendance = a.CanRecordAttendance,
            CanEditAttendance = a.CanEditAttendance,
            CanDeleteAttendance = a.CanDeleteAttendance,
            CanAddLoan = a.CanAddLoan,
            CanPayInstallment = a.CanPayInstallment,
            CanDistributePayroll = a.CanDistributePayroll,
            CanPaySalary = a.CanPaySalary,
            CanAddPoints = a.CanAddPoints,
            CanDeductPoints = a.CanDeductPoints,
            CanApproveRewards = a.CanApproveRewards,
            CanPayRewards = a.CanPayRewards,
            CanExportReports = a.CanExportReports,
            CanRecalculateRewards = a.CanRecalculateRewards,
            CanManageLeaves = a.CanManageLeaves
        }
    };
}
