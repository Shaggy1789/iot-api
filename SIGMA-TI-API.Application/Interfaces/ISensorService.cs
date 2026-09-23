using SIGMA_TI_API.Application.DTOs.Sensors;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface ISensorService
{
    Task<ApiResponse<IEnumerable<SensorDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<SensorDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<SensorDto>> CreateAsync(CreateSensorRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<SensorDto>> UpdateAsync(int id, UpdateSensorRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
