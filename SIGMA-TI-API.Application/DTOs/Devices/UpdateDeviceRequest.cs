namespace SIGMA_TI_API.Application.DTOs.Devices;
using System.ComponentModel.DataAnnotations;
public class UpdateDeviceRequest
{
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [StringLength(50)]
    public string DeviceType { get; set; } = string.Empty;
    [StringLength(200)]
    public string? Location { get; set; }
}
