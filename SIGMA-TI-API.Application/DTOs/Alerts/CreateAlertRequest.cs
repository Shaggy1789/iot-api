namespace SIGMA_TI_API.Application.DTOs.Alerts;
using System.ComponentModel.DataAnnotations;
public class CreateAlertRequest
{
    [Required(ErrorMessage = "DeviceId is required")]
    public int DeviceId { get; set; }
    [Required(ErrorMessage = "SensorId is required")]
    public int SensorId { get; set; }
    [Required(ErrorMessage = "AlertType is required")]
    [StringLength(100, ErrorMessage = "AlertType must not exceed 100 characters")]
    public string AlertType { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Message { get; set; }
}
