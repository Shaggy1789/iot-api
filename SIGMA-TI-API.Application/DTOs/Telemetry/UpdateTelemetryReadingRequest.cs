namespace SIGMA_TI_API.Application.DTOs.Telemetry;
using System.ComponentModel.DataAnnotations;
public class UpdateTelemetryReadingRequest
{
    [StringLength(20)]
    public string? Unit { get; set; }
}
