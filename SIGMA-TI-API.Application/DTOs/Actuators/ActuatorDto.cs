namespace SIGMA_TI_API.Application.DTOs.Actuators;
public class ActuatorDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ActuatorType { get; set; } = string.Empty;
    public int DeviceId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
