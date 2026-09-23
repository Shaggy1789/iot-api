using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IAutomationRuleService
{
    Task<ApiResponse<IEnumerable<AutomationRuleDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<AutomationRuleDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<AutomationRuleDto>> CreateAsync(CreateAutomationRuleRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<AutomationRuleDto>> UpdateAsync(int id, UpdateAutomationRuleRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> ToggleAsync(int id, CancellationToken cancellationToken = default);
}
