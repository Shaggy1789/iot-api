namespace SIGMA_TI_API.Application.DTOs.Actuators;
using System.ComponentModel.DataAnnotations;
public class CreateActuatorRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "ActuatorType is required")]
    [StringLength(50, ErrorMessage = "ActuatorType must not exceed 50 characters")]
    public string ActuatorType { get; set; } = string.Empty;
    [Required(ErrorMessage = "DeviceId is required")]
    public int DeviceId { get; set; }
}
