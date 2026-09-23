using SIGMA_TI_API.Application.DTOs.Alerts;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Domain.Enums;

namespace SIGMA_TI_API.Application.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _alertRepository;

    public AlertService(IAlertRepository alertRepository)
    {
        _alertRepository = alertRepository;
    }

    public async Task<ApiResponse<IEnumerable<AlertDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var alerts = await _alertRepository.GetAllAsync(cancellationToken);
        var dtos = alerts.Select(MapToAlertDto);
        return ApiResponse<IEnumerable<AlertDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<AlertDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetByIdAsync(id, cancellationToken);
        if (alert == null)
            return ApiResponse<AlertDto>.ErrorResponse("Alert not found");
        return ApiResponse<AlertDto>.SuccessResponse(MapToAlertDto(alert));
    }

    public async Task<ApiResponse<IEnumerable<AlertDto>>> GetUnresolvedAsync(CancellationToken cancellationToken = default)
    {
        var alerts = await _alertRepository.GetUnresolvedAsync(cancellationToken);
        var dtos = alerts.Select(MapToAlertDto);
        return ApiResponse<IEnumerable<AlertDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<AlertDto>> CreateAsync(CreateAlertRequest request, CancellationToken cancellationToken = default)
    {
        var alert = new Alert
        {
            DeviceId = request.DeviceId,
            SensorId = request.SensorId,
            AlertType = request.AlertType,
            Severity = AlertSeverity.Info,
            Message = request.Message,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _alertRepository.AddAsync(alert, cancellationToken);
        return ApiResponse<AlertDto>.SuccessResponse(MapToAlertDto(alert));
    }

    public async Task<ApiResponse<AlertDto>> ResolveAsync(int id, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetByIdAsync(id, cancellationToken);
        if (alert == null)
            return ApiResponse<AlertDto>.ErrorResponse("Alert not found");
        alert.IsResolved = true;
        alert.ResolvedAt = DateTime.UtcNow;
        alert.UpdatedAt = DateTime.UtcNow;
        await _alertRepository.UpdateAsync(alert, cancellationToken);
        return ApiResponse<AlertDto>.SuccessResponse(MapToAlertDto(alert));
    }

    private AlertDto MapToAlertDto(Alert alert) => new()
    {
        Id = alert.Id,
        DeviceId = alert.DeviceId,
        SensorId = alert.SensorId,
        AlertType = alert.AlertType,
        Severity = alert.Severity.ToString(),
        Message = alert.Message,
        IsResolved = alert.IsResolved,
        ResolvedAt = alert.ResolvedAt,
        CreatedAt = alert.CreatedAt,
        UpdatedAt = alert.UpdatedAt
    };
}
