using SIGMA_TI_API.Application.DTOs.Devices;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IDeviceService
{
    Task<ApiResponse<IEnumerable<DeviceDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<DeviceDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<DeviceDto>> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<DeviceDto>> UpdateAsync(int id, UpdateDeviceRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
