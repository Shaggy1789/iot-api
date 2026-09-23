using SIGMA_TI_API.Application.DTOs.Actuators;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class ActuatorService : IActuatorService
{
    private readonly IActuatorRepository _actuatorRepository;

    public ActuatorService(IActuatorRepository actuatorRepository) { _actuatorRepository = actuatorRepository; }

    public async Task<ApiResponse<IEnumerable<ActuatorDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var actuators = await _actuatorRepository.GetAllAsync(cancellationToken);
        var dtos = actuators.Where(a => a.IsActive).Select(MapToActuatorDto);
        return ApiResponse<IEnumerable<ActuatorDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<ActuatorDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var actuator = await _actuatorRepository.GetByIdAsync(id, cancellationToken);
        if (actuator == null || !actuator.IsActive)
            return ApiResponse<ActuatorDto>.ErrorResponse("Actuator not found");
        return ApiResponse<ActuatorDto>.SuccessResponse(MapToActuatorDto(actuator));
    }

    public async Task<ApiResponse<ActuatorDto>> CreateAsync(CreateActuatorRequest request, CancellationToken cancellationToken = default)
    {
        var device = await _actuatorRepository.GetDeviceByIdAsync(request.DeviceId, cancellationToken);
        if (device == null || !device.IsActive)
            return ApiResponse<ActuatorDto>.ErrorResponse("Device not found");

        var actuator = new Actuator
        {
            Name = request.Name,
            ActuatorType = request.ActuatorType,
            DeviceId = request.DeviceId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _actuatorRepository.AddAsync(actuator, cancellationToken);
        return ApiResponse<ActuatorDto>.SuccessResponse(MapToActuatorDto(actuator));
    }

    public async Task<ApiResponse<ActuatorDto>> UpdateAsync(int id, UpdateActuatorRequest request, CancellationToken cancellationToken = default)
    {
        var actuator = await _actuatorRepository.GetByIdAsync(id, cancellationToken);
        if (actuator == null || !actuator.IsActive)
            return ApiResponse<ActuatorDto>.ErrorResponse("Actuator not found");

        if (!string.IsNullOrEmpty(request.Name))
            actuator.Name = request.Name;
        if (!string.IsNullOrEmpty(request.ActuatorType))
            actuator.ActuatorType = request.ActuatorType;
        actuator.UpdatedAt = DateTime.UtcNow;

        await _actuatorRepository.UpdateAsync(actuator, cancellationToken);
        return ApiResponse<ActuatorDto>.SuccessResponse(MapToActuatorDto(actuator));
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actuator = await _actuatorRepository.GetByIdAsync(id, cancellationToken);
        if (actuator == null || !actuator.IsActive)
            return ApiResponse<bool>.ErrorResponse("Actuator not found");

        actuator.IsActive = false;
        await _actuatorRepository.UpdateAsync(actuator, cancellationToken);
        return ApiResponse<bool>.SuccessResponse(true, "Actuator deleted successfully");
    }

    private ActuatorDto MapToActuatorDto(Actuator actuator) => new()
    {
        Id = actuator.Id,
        Name = actuator.Name,
        ActuatorType = actuator.ActuatorType,
        DeviceId = actuator.DeviceId,
        IsActive = actuator.IsActive,
        CreatedAt = actuator.CreatedAt,
        UpdatedAt = actuator.UpdatedAt
    };
}
