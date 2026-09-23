namespace SIGMA_TI_API.Application.DTOs.Sensors;
using System.ComponentModel.DataAnnotations;
public class UpdateSensorRequest
{
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [StringLength(50)]
    public string SensorType { get; set; } = string.Empty;
    [StringLength(20)]
    public string? Unit { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
}
