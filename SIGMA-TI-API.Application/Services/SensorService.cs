using SIGMA_TI_API.Application.DTOs.Sensors;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class SensorService : ISensorService
{
    private readonly ISensorRepository _sensorRepository;

    public SensorService(ISensorRepository sensorRepository) { _sensorRepository = sensorRepository; }

    public async Task<ApiResponse<IEnumerable<SensorDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sensors = await _sensorRepository.GetAllAsync(cancellationToken);
        var dtos = sensors.Where(s => s.IsActive).Select(MapToSensorDto);
        return ApiResponse<IEnumerable<SensorDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<SensorDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var sensor = await _sensorRepository.GetByIdAsync(id, cancellationToken);
        if (sensor == null || !sensor.IsActive)
            return ApiResponse<SensorDto>.ErrorResponse("Sensor not found");
        return ApiResponse<SensorDto>.SuccessResponse(MapToSensorDto(sensor));
    }

    public async Task<ApiResponse<SensorDto>> CreateAsync(CreateSensorRequest request, CancellationToken cancellationToken = default)
    {
        var device = await _sensorRepository.GetDeviceByIdAsync(request.DeviceId, cancellationToken);
        if (device == null || !device.IsActive)
            return ApiResponse<SensorDto>.ErrorResponse("Device not found");

        var sensor = new Sensor
        {
            Name = request.Name,
            SensorType = request.SensorType,
            DeviceId = request.DeviceId,
            Unit = request.Unit,
            MinValue = request.MinValue,
            MaxValue = request.MaxValue,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _sensorRepository.AddAsync(sensor, cancellationToken);
        return ApiResponse<SensorDto>.SuccessResponse(MapToSensorDto(sensor));
    }

    public async Task<ApiResponse<SensorDto>> UpdateAsync(int id, UpdateSensorRequest request, CancellationToken cancellationToken = default)
    {
        var sensor = await _sensorRepository.GetByIdAsync(id, cancellationToken);
        if (sensor == null || !sensor.IsActive)
            return ApiResponse<SensorDto>.ErrorResponse("Sensor not found");

        if (!string.IsNullOrEmpty(request.Name))
            sensor.Name = request.Name;
        if (!string.IsNullOrEmpty(request.SensorType))
            sensor.SensorType = request.SensorType;
        if (request.Unit != null)
            sensor.Unit = request.Unit;
        if (request.MinValue != null)
            sensor.MinValue = request.MinValue;
        if (request.MaxValue != null)
            sensor.MaxValue = request.MaxValue;
        sensor.UpdatedAt = DateTime.UtcNow;

        await _sensorRepository.UpdateAsync(sensor, cancellationToken);
        return ApiResponse<SensorDto>.SuccessResponse(MapToSensorDto(sensor));
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var sensor = await _sensorRepository.GetByIdAsync(id, cancellationToken);
        if (sensor == null || !sensor.IsActive)
            return ApiResponse<bool>.ErrorResponse("Sensor not found");

        sensor.IsActive = false;
        await _sensorRepository.UpdateAsync(sensor, cancellationToken);
        return ApiResponse<bool>.SuccessResponse(true, "Sensor deleted successfully");
    }

    private SensorDto MapToSensorDto(Sensor sensor) => new()
    {
        Id = sensor.Id,
        Name = sensor.Name,
        SensorType = sensor.SensorType,
        DeviceId = sensor.DeviceId,
        Unit = sensor.Unit,
        MinValue = sensor.MinValue,
        MaxValue = sensor.MaxValue,
        IsActive = sensor.IsActive,
        CreatedAt = sensor.CreatedAt,
        UpdatedAt = sensor.UpdatedAt
    };
}
