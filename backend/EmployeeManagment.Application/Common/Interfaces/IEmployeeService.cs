using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetPagedAsync(string? search, bool? isActive, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken cancellationToken = default);
    /// <returns>Updated employee, or null if not found.</returns>
    Task<EmployeeDto?> UpdateAsync(int id, SaveEmployeeRequest request, CancellationToken cancellationToken = default);
    /// <returns>True if deleted, false if not found.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
