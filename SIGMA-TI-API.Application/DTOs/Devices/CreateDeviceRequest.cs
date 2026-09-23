namespace SIGMA_TI_API.Application.DTOs.Devices;
using System.ComponentModel.DataAnnotations;
public class CreateDeviceRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "DeviceType is required")]
    [StringLength(50, ErrorMessage = "DeviceType must not exceed 50 characters")]
    public string DeviceType { get; set; } = string.Empty;
    [Required(ErrorMessage = "SerialNumber is required")]
    [StringLength(100, ErrorMessage = "SerialNumber must not exceed 100 characters")]
    public string SerialNumber { get; set; } = string.Empty;
    [StringLength(200)]
    public string? Location { get; set; }
}
