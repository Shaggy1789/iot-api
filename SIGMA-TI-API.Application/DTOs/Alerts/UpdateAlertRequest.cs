namespace SIGMA_TI_API.Application.DTOs.Alerts;
using System.ComponentModel.DataAnnotations;
public class UpdateAlertRequest
{
    [StringLength(100)]
    public string? AlertType { get; set; }
    [StringLength(1000)]
    public string? Message { get; set; }
}
