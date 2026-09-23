using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class AutomationRuleRepository : IAutomationRuleRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public AutomationRuleRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<AutomationRule>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.AutomationRules.ToListAsync(cancellationToken);
    public async Task<AutomationRule?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.AutomationRules.FindAsync(new object[] { id }, cancellationToken);
    public async Task<AutomationRule?> GetByNameAsync(string name, CancellationToken cancellationToken = default) => await _dbContext.AutomationRules.FirstOrDefaultAsync(e => e.Name == name, cancellationToken);
    public async Task AddAsync(AutomationRule entity, CancellationToken cancellationToken = default) { await _dbContext.AutomationRules.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(AutomationRule entity, CancellationToken cancellationToken = default) { _dbContext.AutomationRules.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default) => await _dbContext.AutomationRules.AnyAsync(e => e.Name == name, cancellationToken);
}
