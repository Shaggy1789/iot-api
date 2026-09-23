using System.ComponentModel.DataAnnotations;

namespace SIGMA_TI_API.Application.DTOs.Auth;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
