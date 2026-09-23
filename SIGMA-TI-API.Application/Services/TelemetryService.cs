using SIGMA_TI_API.Application.DTOs.Telemetry;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class TelemetryService : ITelemetryService
{
    private readonly ITelemetryRepository _telemetryRepository;

    public TelemetryService(ITelemetryRepository telemetryRepository)
    {
        _telemetryRepository = telemetryRepository;
    }

    public async Task<ApiResponse<IEnumerable<TelemetryReadingDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var readings = await _telemetryRepository.GetAllAsync(cancellationToken);
        var dtos = readings.Select(MapToTelemetryReadingDto);
        return ApiResponse<IEnumerable<TelemetryReadingDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<TelemetryReadingDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var reading = await _telemetryRepository.GetByIdAsync(id, cancellationToken);
        if (reading == null)
            return ApiResponse<TelemetryReadingDto>.ErrorResponse("Telemetry reading not found");
        return ApiResponse<TelemetryReadingDto>.SuccessResponse(MapToTelemetryReadingDto(reading));
    }

    public async Task<ApiResponse<IEnumerable<TelemetryReadingDto>>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default)
    {
        var readings = await _telemetryRepository.GetByDeviceIdAsync(deviceId, cancellationToken);
        var dtos = readings.Select(MapToTelemetryReadingDto);
        return ApiResponse<IEnumerable<TelemetryReadingDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<TelemetryReadingDto>> CreateAsync(CreateTelemetryReadingRequest request, CancellationToken cancellationToken = default)
    {
        var reading = new TelemetryReading
        {
            DeviceId = request.DeviceId,
            SensorId = request.SensorId,
            Value = request.Value,
            Unit = request.Unit,
            Timestamp = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        await _telemetryRepository.AddAsync(reading, cancellationToken);
        return ApiResponse<TelemetryReadingDto>.SuccessResponse(MapToTelemetryReadingDto(reading));
    }

    private TelemetryReadingDto MapToTelemetryReadingDto(TelemetryReading reading) => new()
    {
        Id = reading.Id,
        DeviceId = reading.DeviceId,
        SensorId = reading.SensorId,
        Value = reading.Value,
        Unit = reading.Unit,
        Timestamp = reading.Timestamp,
        CreatedAt = reading.CreatedAt
    };
}
