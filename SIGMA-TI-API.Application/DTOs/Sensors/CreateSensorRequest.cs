namespace SIGMA_TI_API.Application.DTOs.Sensors;
using System.ComponentModel.DataAnnotations;
public class CreateSensorRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "SensorType is required")]
    [StringLength(50, ErrorMessage = "SensorType must not exceed 50 characters")]
    public string SensorType { get; set; } = string.Empty;
    [Required(ErrorMessage = "DeviceId is required")]
    public int DeviceId { get; set; }
    [StringLength(20)]
    public string? Unit { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
}
