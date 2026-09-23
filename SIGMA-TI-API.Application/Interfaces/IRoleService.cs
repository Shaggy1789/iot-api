using SIGMA_TI_API.Application.DTOs.Roles;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IRoleService
{
    Task<ApiResponse<IEnumerable<RoleDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<RoleDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<RoleDto>> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
