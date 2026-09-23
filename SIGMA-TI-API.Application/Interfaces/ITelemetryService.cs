using SIGMA_TI_API.Application.DTOs.Telemetry;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface ITelemetryService
{
    Task<ApiResponse<IEnumerable<TelemetryReadingDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<TelemetryReadingDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<IEnumerable<TelemetryReadingDto>>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default);
    Task<ApiResponse<TelemetryReadingDto>> CreateAsync(CreateTelemetryReadingRequest request, CancellationToken cancellationToken = default);
}
