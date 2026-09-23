namespace SIGMA_TI_API.Application.DTOs.Roles;
using System.ComponentModel.DataAnnotations;
public class UpdateRoleRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters")]
    public string Name { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
}
