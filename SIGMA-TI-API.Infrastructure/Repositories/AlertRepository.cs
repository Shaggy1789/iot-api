using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public AlertRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<Alert>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.Alerts.ToListAsync(cancellationToken);
    public async Task<Alert?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.Alerts.FindAsync(new object[] { id }, cancellationToken);
    public async Task<IEnumerable<Alert>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default) => await _dbContext.Alerts.Where(e => e.DeviceId == deviceId).ToListAsync(cancellationToken);
    public async Task<IEnumerable<Alert>> GetUnresolvedAsync(CancellationToken cancellationToken = default) => await _dbContext.Alerts.Where(e => !e.IsResolved).ToListAsync(cancellationToken);
    public async Task AddAsync(Alert entity, CancellationToken cancellationToken = default) { await _dbContext.Alerts.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(Alert entity, CancellationToken cancellationToken = default) { _dbContext.Alerts.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task<bool> NameExistsAsync(string alertType, CancellationToken cancellationToken = default) => await _dbContext.Alerts.AnyAsync(e => e.AlertType == alertType, cancellationToken);
}
