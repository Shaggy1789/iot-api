using SIGMA_TI_API.Application.DTOs.Users;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IUserService
{
    Task<ApiResponse<IEnumerable<UserDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserDto>> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserProfileDto>> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserProfileDto>> UpdateProfileAsync(int userId, ProfileUserRequest request, CancellationToken cancellationToken = default);
}
