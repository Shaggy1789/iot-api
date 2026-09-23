using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IAutomationRuleRepository
{
    Task<IEnumerable<AutomationRule>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AutomationRule?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<AutomationRule?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task AddAsync(AutomationRule entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(AutomationRule entity, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default);
}
