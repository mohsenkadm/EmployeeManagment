using EmployeeManagment.Application.Common.Exceptions;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using EmployeeManagment.Domain.Entities;
using EmployeeManagment.Domain.Enums;
using EmployeeManagment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public EmployeeService(AppDbContext context, ICurrentUserService currentUser, IAuditService audit)
    {
        _context = context;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(string? search, bool? isActive, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        // Same normalization as WPF PaginationHelper.ApplyPaging
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 25;

        var query = _context.Employees.AsNoTracking().AsQueryable();
        search = search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(e => e.Name.Contains(search) || e.PhoneNumber.Contains(search) || e.WorkAddress.Contains(search));
        }

        if (isActive == true) query = query.Where(e => e.IsActive);
        if (isActive == false) query = query.Where(e => !e.IsActive);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.EmployeeId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<EmployeeDto>
        {
            Items = items.Select(ToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == id, cancellationToken);
        return employee == null ? null : ToDto(employee);
    }

    public async Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        await _currentUser.RequirePermissionAsync(AppPermission.AddEmployee, cancellationToken);

        var employee = new Employee
        {
            Name = request.Name.Trim(),
            PhoneNumber = (request.PhoneNumber ?? string.Empty).Trim(),
            Salary = request.Salary,
            WorkAddress = (request.WorkAddress ?? string.Empty).Trim(),
            IsActive = request.IsActive,
            SalaryType = request.SalaryType,
            LateDeductionAmount = request.LateDeductionAmount,
            OvertimeHourAmount = request.OvertimeHourAmount,
            CreatedDate = DateTime.Now
        };
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync("Create", "Employee", employee.EmployeeId, request.Name.Trim());
        return ToDto(employee);
    }

    public async Task<EmployeeDto?> UpdateAsync(int id, SaveEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        await _currentUser.RequirePermissionAsync(AppPermission.EditEmployee, cancellationToken);

        var existing = await _context.Employees.FindAsync(new object[] { id }, cancellationToken);
        if (existing == null) return null;

        existing.Name = request.Name.Trim();
        existing.PhoneNumber = (request.PhoneNumber ?? string.Empty).Trim();
        existing.Salary = request.Salary;
        existing.WorkAddress = (request.WorkAddress ?? string.Empty).Trim();
        existing.IsActive = request.IsActive;
        existing.SalaryType = request.SalaryType;
        existing.LateDeductionAmount = request.LateDeductionAmount;
        existing.OvertimeHourAmount = request.OvertimeHourAmount;

        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Update", "Employee", id, request.Name.Trim());
        return ToDto(existing);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _currentUser.RequirePermissionAsync(AppPermission.DeleteEmployee, cancellationToken);

        var employee = await _context.Employees.FindAsync(new object[] { id }, cancellationToken);
        if (employee == null) return false;

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("Delete", "Employee", employee.EmployeeId, employee.Name);
        return true;
    }

    /// <summary>Same rules as WPF EmployeeDialog.ValidateInputs (decimal parsing is handled by model binding).</summary>
    private static void Validate(SaveEmployeeRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("الرجاء إدخال اسم الموظف");
        if (request.Salary < 0)
            throw new ValidationException("الرجاء إدخال راتب صحيح");
    }

    private static EmployeeDto ToDto(Employee e) => new()
    {
        EmployeeId = e.EmployeeId,
        Name = e.Name,
        PhoneNumber = e.PhoneNumber,
        Salary = e.Salary,
        SalaryType = e.SalaryType,
        LateDeductionAmount = e.LateDeductionAmount,
        OvertimeHourAmount = e.OvertimeHourAmount,
        WorkAddress = e.WorkAddress,
        IsActive = e.IsActive,
        CreatedDate = e.CreatedDate
    };
}
