using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogRepository;

    public AuditLogService(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<ApiResponse<IEnumerable<AuditLogDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var logs = await _auditLogRepository.GetAllAsync(cancellationToken);
        var dtos = logs.Select(MapToAuditLogDto);
        return ApiResponse<IEnumerable<AuditLogDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<IEnumerable<AuditLogDto>>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var logs = await _auditLogRepository.GetByUserIdAsync(userId, cancellationToken);
        var dtos = logs.Select(MapToAuditLogDto);
        return ApiResponse<IEnumerable<AuditLogDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<IEnumerable<AuditLogDto>>> GetByEntityTypeAsync(string entityType, CancellationToken cancellationToken = default)
    {
        var logs = await _auditLogRepository.GetByEntityTypeAsync(entityType, cancellationToken);
        var dtos = logs.Select(MapToAuditLogDto);
        return ApiResponse<IEnumerable<AuditLogDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<AuditLogDto>> CreateAsync(CreateAuditLogRequest request, CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            UserId = request.UserId,
            Action = request.Action,
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            Details = request.Details,
            IpAddress = request.IpAddress,
            CreatedAt = DateTime.UtcNow
        };
        await _auditLogRepository.AddAsync(log, cancellationToken);
        return ApiResponse<AuditLogDto>.SuccessResponse(MapToAuditLogDto(log));
    }

    private AuditLogDto MapToAuditLogDto(AuditLog log) => new()
    {
        Id = log.Id,
        UserId = log.UserId,
        Action = log.Action,
        EntityType = log.EntityType,
        EntityId = log.EntityId,
        Details = log.Details,
        IpAddress = log.IpAddress,
        CreatedAt = log.CreatedAt
    };
}
