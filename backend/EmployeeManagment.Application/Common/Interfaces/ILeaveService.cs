using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface ILeaveService
{
    Task<LeaveListResultDto> GetAsync(LeaveQuery query, CancellationToken cancellationToken = default);
    Task<LeaveDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // The three operations below require ManageLeaves
    Task<LeaveDto> CreateAsync(SaveLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveDto?> UpdateAsync(int id, SaveLeaveRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
