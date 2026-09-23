using System.ComponentModel.DataAnnotations;

namespace SIGMA_TI_API.Application.DTOs.Auth;

public class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
