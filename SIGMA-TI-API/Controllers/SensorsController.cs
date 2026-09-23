using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGMA_TI_API.Application.DTOs.Sensors;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SensorsController : ControllerBase
{
    private readonly ISensorService _sensorService;
    private readonly CreateSensorRequestValidator _createValidator;
    private readonly UpdateSensorRequestValidator _updateValidator;

    public SensorsController(
        ISensorService sensorService,
        CreateSensorRequestValidator createValidator,
        UpdateSensorRequestValidator updateValidator)
    {
        _sensorService = sensorService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
    {
        var response = await _sensorService.GetAllAsync(cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var response = await _sensorService.GetByIdAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSensorRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _createValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<SensorDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _sensorService.CreateAsync(request, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSensorRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = _updateValidator.Validate(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return BadRequest(ApiResponse<SensorDto>.ErrorResponse("Validation failed", errors));
        }

        var response = await _sensorService.UpdateAsync(id, request, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var response = await _sensorService.DeleteAsync(id, cancellationToken);
        return response.Success ? Ok(response) : NotFound(response);
    }
}
