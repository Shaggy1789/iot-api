using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IAuditLogService
{
    Task<ApiResponse<IEnumerable<AuditLogDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<IEnumerable<AuditLogDto>>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<ApiResponse<IEnumerable<AuditLogDto>>> GetByEntityTypeAsync(string entityType, CancellationToken cancellationToken = default);
    Task<ApiResponse<AuditLogDto>> CreateAsync(CreateAuditLogRequest request, CancellationToken cancellationToken = default);
}
