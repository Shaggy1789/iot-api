using SIGMA_TI_API.Application.DTOs.Roles;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository) { _roleRepository = roleRepository; }

    public async Task<ApiResponse<IEnumerable<RoleDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetAllAsync(cancellationToken);
        var dtos = roles.Where(r => r.IsActive).Select(MapToRoleDto);
        return ApiResponse<IEnumerable<RoleDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<RoleDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null || !role.IsActive)
            return ApiResponse<RoleDto>.ErrorResponse("Role not found");
        return ApiResponse<RoleDto>.SuccessResponse(MapToRoleDto(role));
    }

    public async Task<ApiResponse<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var existingRole = await _roleRepository.GetByNameAsync(request.Name, cancellationToken);
        if (existingRole != null)
            return ApiResponse<RoleDto>.ErrorResponse("A role with this name already exists");

        var role = new Role
        {
            Name = request.Name,
            Description = request.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _roleRepository.AddAsync(role, cancellationToken);
        return ApiResponse<RoleDto>.SuccessResponse(MapToRoleDto(role));
    }

    public async Task<ApiResponse<RoleDto>> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null || !role.IsActive)
            return ApiResponse<RoleDto>.ErrorResponse("Role not found");

        role.Name = request.Name;
        role.Description = request.Description;
        role.UpdatedAt = DateTime.UtcNow;

        await _roleRepository.UpdateAsync(role, cancellationToken);
        return ApiResponse<RoleDto>.SuccessResponse(MapToRoleDto(role));
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null || !role.IsActive)
            return ApiResponse<bool>.ErrorResponse("Role not found");

        role.IsActive = false;
        await _roleRepository.UpdateAsync(role, cancellationToken);
        return ApiResponse<bool>.SuccessResponse(true, "Role deleted successfully");
    }

    private RoleDto MapToRoleDto(Role role) => new()
    {
        Id = role.Id,
        Name = role.Name,
        Description = role.Description,
        IsActive = role.IsActive,
        CreatedAt = role.CreatedAt,
        UpdatedAt = role.UpdatedAt
    };
}
