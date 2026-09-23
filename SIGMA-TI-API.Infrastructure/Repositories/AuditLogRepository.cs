using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public AuditLogRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<AuditLog>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.AuditLogs.ToListAsync(cancellationToken);
    public async Task<AuditLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.AuditLogs.FindAsync(new object[] { id }, cancellationToken);
    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default) => await _dbContext.AuditLogs.Where(e => e.UserId == userId).ToListAsync(cancellationToken);
    public async Task<IEnumerable<AuditLog>> GetByEntityTypeAsync(string entityType, CancellationToken cancellationToken = default) => await _dbContext.AuditLogs.Where(e => e.EntityType == entityType).ToListAsync(cancellationToken);
    public async Task AddAsync(AuditLog entity, CancellationToken cancellationToken = default) { await _dbContext.AuditLogs.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
}
