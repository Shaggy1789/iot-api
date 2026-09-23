using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class AutomationRuleService : IAutomationRuleService
{
    private readonly IAutomationRuleRepository _automationRuleRepository;

    public AutomationRuleService(IAutomationRuleRepository automationRuleRepository)
    {
        _automationRuleRepository = automationRuleRepository;
    }

    public async Task<ApiResponse<IEnumerable<AutomationRuleDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rules = await _automationRuleRepository.GetAllAsync(cancellationToken);
        var dtos = rules.Select(MapToAutomationRuleDto);
        return ApiResponse<IEnumerable<AutomationRuleDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<AutomationRuleDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var rule = await _automationRuleRepository.GetByIdAsync(id, cancellationToken);
        if (rule == null)
            return ApiResponse<AutomationRuleDto>.ErrorResponse("Automation rule not found");
        return ApiResponse<AutomationRuleDto>.SuccessResponse(MapToAutomationRuleDto(rule));
    }

    public async Task<ApiResponse<AutomationRuleDto>> CreateAsync(CreateAutomationRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = new AutomationRule
        {
            Name = request.Name,
            Description = request.Description,
            ConditionExpression = request.ConditionExpression,
            ActionExpression = request.ActionExpression,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _automationRuleRepository.AddAsync(rule, cancellationToken);
        return ApiResponse<AutomationRuleDto>.SuccessResponse(MapToAutomationRuleDto(rule));
    }

    public async Task<ApiResponse<AutomationRuleDto>> UpdateAsync(int id, UpdateAutomationRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = await _automationRuleRepository.GetByIdAsync(id, cancellationToken);
        if (rule == null)
            return ApiResponse<AutomationRuleDto>.ErrorResponse("Automation rule not found");

        if (!string.IsNullOrEmpty(request.Name))
            rule.Name = request.Name;
        if (!string.IsNullOrEmpty(request.Description))
            rule.Description = request.Description;
        if (!string.IsNullOrEmpty(request.ConditionExpression))
            rule.ConditionExpression = request.ConditionExpression;
        if (!string.IsNullOrEmpty(request.ActionExpression))
            rule.ActionExpression = request.ActionExpression;
        rule.UpdatedAt = DateTime.UtcNow;

        await _automationRuleRepository.UpdateAsync(rule, cancellationToken);
        return ApiResponse<AutomationRuleDto>.SuccessResponse(MapToAutomationRuleDto(rule));
    }

    public async Task<ApiResponse<bool>> ToggleAsync(int id, CancellationToken cancellationToken = default)
    {
        var rule = await _automationRuleRepository.GetByIdAsync(id, cancellationToken);
        if (rule == null)
            return ApiResponse<bool>.ErrorResponse("Automation rule not found");
        rule.IsActive = !rule.IsActive;
        await _automationRuleRepository.UpdateAsync(rule, cancellationToken);
        return ApiResponse<bool>.SuccessResponse(rule.IsActive, "Rule toggled successfully");
    }

    private AutomationRuleDto MapToAutomationRuleDto(AutomationRule rule) => new()
    {
        Id = rule.Id,
        Name = rule.Name,
        Description = rule.Description,
        ConditionExpression = rule.ConditionExpression,
        ActionExpression = rule.ActionExpression,
        IsActive = rule.IsActive,
        CreatedAt = rule.CreatedAt,
        UpdatedAt = rule.UpdatedAt
    };
}
