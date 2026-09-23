namespace SIGMA_TI_API.Application.DTOs.Users;
using System.ComponentModel.DataAnnotations;
public class ProfileUserRequest
{
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
}
