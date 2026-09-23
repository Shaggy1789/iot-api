using SIGMA_TI_API.Application.DTOs.Actuators;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IActuatorService
{
    Task<ApiResponse<IEnumerable<ActuatorDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<ActuatorDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<ActuatorDto>> CreateAsync(CreateActuatorRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<ActuatorDto>> UpdateAsync(int id, UpdateActuatorRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
