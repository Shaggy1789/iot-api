using SIGMA_TI_API.Application.DTOs.Alerts;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IAlertService
{
    Task<ApiResponse<IEnumerable<AlertDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<AlertDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<IEnumerable<AlertDto>>> GetUnresolvedAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<AlertDto>> CreateAsync(CreateAlertRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<AlertDto>> ResolveAsync(int id, CancellationToken cancellationToken = default);
}
