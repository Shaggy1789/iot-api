namespace SIGMA_TI_API.Application.DTOs.Actuators;
using System.ComponentModel.DataAnnotations;
public class UpdateActuatorRequest
{
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [StringLength(50)]
    public string ActuatorType { get; set; } = string.Empty;
}
