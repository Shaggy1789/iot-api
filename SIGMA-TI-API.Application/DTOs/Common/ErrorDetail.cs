namespace SIGMA_TI_API.Application.DTOs.Common;

public class ErrorDetail
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string? ErrorCode { get; set; }
}
