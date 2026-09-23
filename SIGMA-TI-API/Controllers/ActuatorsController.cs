using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGMA_TI_API.Application.DTOs.Actuators;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ActuatorsController : ControllerBase
{
    private readonly IActuatorService _actuatorService;
    private readonly CreateActuatorRequestValidator _createValidator;
    private readonly UpdateActuatorRequestValidator _updateValidator;

    public ActuatorsController(
        IActuatorService actuatorService,
        CreateActuatorRequestValidator createValidator,
        UpdateActuatorRequestValidator updateValidator)
    {
        _actuatorService = actuatorService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
    {
        var response = await _actuatorService.GetAllAsync(cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var response = await _actuatorService.GetByIdAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateActuatorRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _createValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<ActuatorDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _actuatorService.CreateAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateActuatorRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _updateValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<ActuatorDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _actuatorService.UpdateAsync(id, request, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var response = await _actuatorService.DeleteAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }
}
