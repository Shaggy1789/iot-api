using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly CreateAuditLogRequestValidator _createValidator;

    public AuditLogsController(
        IAuditLogService auditLogService,
        CreateAuditLogRequestValidator createValidator)
    {
        _auditLogService = auditLogService;
        _createValidator = createValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
    {
        var response = await _auditLogService.GetAllAsync(cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetByUserId(int userId, CancellationToken cancellationToken = default)
    {
        var response = await _auditLogService.GetByUserIdAsync(userId, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpGet("entity/{entityType}")]
    public async Task<IActionResult> GetByEntityType(string entityType, CancellationToken cancellationToken = default)
    {
        var response = await _auditLogService.GetByEntityTypeAsync(entityType, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAuditLogRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _createValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<AuditLogDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _auditLogService.CreateAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }
}
