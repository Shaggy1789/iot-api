using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AutomationRulesController : ControllerBase
{
    private readonly IAutomationRuleService _automationRuleService;
    private readonly CreateAutomationRuleRequestValidator _createValidator;
    private readonly UpdateAutomationRuleRequestValidator _updateValidator;

    public AutomationRulesController(
        IAutomationRuleService automationRuleService,
        CreateAutomationRuleRequestValidator createValidator,
        UpdateAutomationRuleRequestValidator updateValidator)
    {
        _automationRuleService = automationRuleService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
    {
        var response = await _automationRuleService.GetAllAsync(cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var response = await _automationRuleService.GetByIdAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAutomationRuleRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _createValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<AutomationRuleDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _automationRuleService.CreateAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAutomationRuleRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _updateValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<AutomationRuleDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _automationRuleService.UpdateAsync(id, request, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpPost("{id}/toggle")]
    public async Task<IActionResult> Toggle(int id, CancellationToken cancellationToken = default)
    {
        var response = await _automationRuleService.ToggleAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }
}
