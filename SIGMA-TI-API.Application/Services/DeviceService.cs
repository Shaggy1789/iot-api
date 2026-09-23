using SIGMA_TI_API.Application.DTOs.Devices;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _deviceRepository;

    public DeviceService(IDeviceRepository deviceRepository) { _deviceRepository = deviceRepository; }

    public async Task<ApiResponse<IEnumerable<DeviceDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var devices = await _deviceRepository.GetAllAsync(cancellationToken);
        var dtos = devices.Where(d => d.IsActive).Select(MapToDeviceDto);
        return ApiResponse<IEnumerable<DeviceDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<DeviceDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var device = await _deviceRepository.GetByIdAsync(id, cancellationToken);
        if (device == null || !device.IsActive)
            return ApiResponse<DeviceDto>.ErrorResponse("Device not found");
        return ApiResponse<DeviceDto>.SuccessResponse(MapToDeviceDto(device));
    }

    public async Task<ApiResponse<DeviceDto>> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default)
    {
        var existingDevice = await _deviceRepository.GetBySerialNumberAsync(request.SerialNumber, cancellationToken);
        if (existingDevice != null)
            return ApiResponse<DeviceDto>.ErrorResponse("A device with this serial number already exists");

        var device = new Device
        {
            Name = request.Name,
            DeviceType = request.DeviceType,
            SerialNumber = request.SerialNumber,
            Location = request.Location,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _deviceRepository.AddAsync(device, cancellationToken);
        return ApiResponse<DeviceDto>.SuccessResponse(MapToDeviceDto(device));
    }

    public async Task<ApiResponse<DeviceDto>> UpdateAsync(int id, UpdateDeviceRequest request, CancellationToken cancellationToken = default)
    {
        var device = await _deviceRepository.GetByIdAsync(id, cancellationToken);
        if (device == null || !device.IsActive)
            return ApiResponse<DeviceDto>.ErrorResponse("Device not found");

        if (!string.IsNullOrEmpty(request.Name))
            device.Name = request.Name;
        if (!string.IsNullOrEmpty(request.DeviceType))
            device.DeviceType = request.DeviceType;
        if (!string.IsNullOrEmpty(request.Location))
            device.Location = request.Location;
        device.UpdatedAt = DateTime.UtcNow;

        await _deviceRepository.UpdateAsync(device, cancellationToken);
        return ApiResponse<DeviceDto>.SuccessResponse(MapToDeviceDto(device));
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var device = await _deviceRepository.GetByIdAsync(id, cancellationToken);
        if (device == null || !device.IsActive)
            return ApiResponse<bool>.ErrorResponse("Device not found");

        device.IsActive = false;
        await _deviceRepository.UpdateAsync(device, cancellationToken);
        return ApiResponse<bool>.SuccessResponse(true, "Device deleted successfully");
    }

    private DeviceDto MapToDeviceDto(Device device) => new()
    {
        Id = device.Id,
        Name = device.Name,
        DeviceType = device.DeviceType,
        SerialNumber = device.SerialNumber,
        Location = device.Location,
        IsActive = device.IsActive,
        CreatedAt = device.CreatedAt,
        UpdatedAt = device.UpdatedAt
    };
}
