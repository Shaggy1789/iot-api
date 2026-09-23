namespace SIGMA_TI_API.Application.DTOs.Telemetry;
using System.ComponentModel.DataAnnotations;
public class CreateTelemetryReadingRequest
{
    [Required(ErrorMessage = "DeviceId is required")]
    public int DeviceId { get; set; }
    [Required(ErrorMessage = "SensorId is required")]
    public int SensorId { get; set; }
    [Required(ErrorMessage = "Value is required")]
    public decimal Value { get; set; }
    [StringLength(20)]
    public string? Unit { get; set; }
}
